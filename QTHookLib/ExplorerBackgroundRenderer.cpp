#include "ExplorerBackgroundRenderer.h"

#include <shlwapi.h>
#include <wincodec.h>
#include <wrl/client.h>

#include <algorithm>
#include <atomic>
#include <cstddef>
#include <cstdlib>
#include <cstring>
#include <cwchar>
#include <cwctype>
#include <memory>
#include <mutex>
#include <new>
#include <limits>
#include <string>
#include <unordered_map>
#include <utility>
#include <vector>

#pragma comment(lib, "Msimg32.lib")
#pragma comment(lib, "Shlwapi.lib")
#pragma comment(lib, "Windowscodecs.lib")

namespace qttabbar {
namespace background {
namespace {

constexpr wchar_t kRegisteredWindowProperty[] =
    L"QTTabBar.NativeEnhanced.BackgroundWindow";
// where the options save how everything looks.
constexpr wchar_t kSettingsKey[] = L"Software\\QTTabBar\\Config\\Skin";

struct ImageAsset {
    ~ImageAsset() {
        if(memoryDc != nullptr && previousBitmap != nullptr && previousBitmap != HGDI_ERROR) {
            ::SelectObject(memoryDc, previousBitmap);
        }
        if(bitmap != nullptr) {
            ::DeleteObject(bitmap);
        }
        if(memoryDc != nullptr) {
            ::DeleteDC(memoryDc);
        }
    }

    std::wstring path;
    HDC memoryDc = nullptr;
    HBITMAP bitmap = nullptr;
    HGDIOBJ previousBitmap = nullptr;
    SIZE size{};
    mutable std::mutex drawMutex;
};

struct ConfigSnapshot {
    Settings settings;
    std::vector<std::wstring> images;
    // where the pictures of the folder start. the first one can be a single picture from somewhere else.
    std::size_t folderStart = 0;
};

struct WindowState {
    SIZE lastSize{};
    std::shared_ptr<ImageAsset> image;
};

std::wstring ToLower(std::wstring value) {
    std::transform(value.begin(), value.end(), value.begin(),
        [](wchar_t ch) { return static_cast<wchar_t>(std::towlower(ch)); });
    return value;
}

bool FileExists(const std::wstring& path) {
    const DWORD attributes = ::GetFileAttributesW(path.c_str());
    return attributes != INVALID_FILE_ATTRIBUTES && (attributes & FILE_ATTRIBUTE_DIRECTORY) == 0;
}

bool DirectoryExists(const std::wstring& path) {
    const DWORD attributes = ::GetFileAttributesW(path.c_str());
    return attributes != INVALID_FILE_ATTRIBUTES && (attributes & FILE_ATTRIBUTE_DIRECTORY) != 0;
}

bool IsSupportedImage(const std::wstring& name) {
    const std::wstring lower = ToLower(name);
    return lower.size() > 4 &&
        (lower.compare(lower.size() - 4, 4, L".png") == 0 ||
         lower.compare(lower.size() - 4, 4, L".bmp") == 0 ||
         lower.compare(lower.size() - 4, 4, L".jpg") == 0 ||
         (lower.size() > 5 && lower.compare(lower.size() - 5, 5, L".jpeg") == 0));
}

void EnumerateImages(const std::wstring& directory, std::vector<std::wstring>& paths) {
    if(!DirectoryExists(directory)) {
        return;
    }
    const auto first = static_cast<std::ptrdiff_t>(paths.size());
    WIN32_FIND_DATAW data{};
    const std::wstring pattern = directory + L"\\*";
    HANDLE find = ::FindFirstFileW(pattern.c_str(), &data);
    if(find == INVALID_HANDLE_VALUE) {
        return;
    }
    do {
        if((data.dwFileAttributes & FILE_ATTRIBUTE_DIRECTORY) == 0 && IsSupportedImage(data.cFileName)) {
            paths.push_back(directory + L"\\" + data.cFileName);
        }
    } while(::FindNextFileW(find, &data));
    ::FindClose(find);
    std::sort(paths.begin() + first, paths.end(), [](const std::wstring& left, const std::wstring& right) {
        return ToLower(left) < ToLower(right);
    });
}

std::shared_ptr<ImageAsset> LoadImage(const std::wstring& path) {
    using Microsoft::WRL::ComPtr;

    ComPtr<IWICImagingFactory> factory;
    HRESULT result = ::CoCreateInstance(CLSID_WICImagingFactory, nullptr,
        CLSCTX_INPROC_SERVER, IID_PPV_ARGS(&factory));
    if(FAILED(result)) {
        return {};
    }

    ComPtr<IWICBitmapDecoder> decoder;
    result = factory->CreateDecoderFromFilename(path.c_str(), nullptr, GENERIC_READ,
        WICDecodeMetadataCacheOnLoad, &decoder);
    if(FAILED(result)) {
        return {};
    }

    ComPtr<IWICBitmapFrameDecode> frame;
    result = decoder->GetFrame(0, &frame);
    if(FAILED(result)) {
        return {};
    }

    UINT width = 0;
    UINT height = 0;
    result = frame->GetSize(&width, &height);
    if(FAILED(result) || width == 0 || height == 0 ||
       width > static_cast<UINT>((std::numeric_limits<LONG>::max)()) ||
       height > static_cast<UINT>((std::numeric_limits<LONG>::max)()) ||
       width > (std::numeric_limits<UINT>::max)() / 4) {
        return {};
    }

    const UINT stride = width * 4;
    if(height > (std::numeric_limits<UINT>::max)() / stride) {
        return {};
    }
    const UINT bufferSize = stride * height;

    ComPtr<IWICFormatConverter> converter;
    result = factory->CreateFormatConverter(&converter);
    if(FAILED(result)) {
        return {};
    }
    result = converter->Initialize(frame.Get(), GUID_WICPixelFormat32bppPBGRA,
        WICBitmapDitherTypeNone, nullptr, 0.0, WICBitmapPaletteTypeCustom);
    if(FAILED(result)) {
        return {};
    }

    auto image = std::make_shared<ImageAsset>();
    image->path = path;
    image->size.cx = static_cast<LONG>(width);
    image->size.cy = static_cast<LONG>(height);
    image->memoryDc = ::CreateCompatibleDC(nullptr);
    if(image->memoryDc == nullptr) {
        return {};
    }
    BITMAPINFO bitmapInfo{};
    bitmapInfo.bmiHeader.biSize = sizeof(BITMAPINFOHEADER);
    bitmapInfo.bmiHeader.biWidth = image->size.cx;
    bitmapInfo.bmiHeader.biHeight = -image->size.cy;
    bitmapInfo.bmiHeader.biPlanes = 1;
    bitmapInfo.bmiHeader.biBitCount = 32;
    bitmapInfo.bmiHeader.biCompression = BI_RGB;
    void* destinationBits = nullptr;
    image->bitmap = ::CreateDIBSection(image->memoryDc, &bitmapInfo, DIB_RGB_COLORS,
        &destinationBits, nullptr, 0);
    if(image->bitmap == nullptr || destinationBits == nullptr) {
        return {};
    }

    result = converter->CopyPixels(nullptr, stride, bufferSize,
        static_cast<BYTE*>(destinationBits));
    if(FAILED(result)) {
        return {};
    }

    image->previousBitmap = ::SelectObject(image->memoryDc, image->bitmap);
    if(image->previousBitmap == nullptr || image->previousBitmap == HGDI_ERROR) {
        return {};
    }
    return image;
}

class Renderer {
public:
    Renderer() noexcept {
    }

    HRESULT Initialize() {
        std::lock_guard<std::mutex> loadGuard(loadMutex_);
        if(active_.load(std::memory_order_acquire)) {
            return S_OK;
        }
        if((::GetAsyncKeyState(VK_ESCAPE) & 0x8000) != 0) {
            return HRESULT_FROM_WIN32(ERROR_CANCELLED);
        }
        const Settings settings = ReadSettings();
        if(!settings.enabled) {
            return S_FALSE;
        }

        std::shared_ptr<const ConfigSnapshot> snapshot = BuildSnapshot(settings);
        if(!snapshot || snapshot->images.empty()) {
            return HRESULT_FROM_WIN32(ERROR_FILE_NOT_FOUND);
        }
        {
            std::lock_guard<std::mutex> stateGuard(stateMutex_);
            config_ = std::move(snapshot);
            windows_.clear();
            topWindows_.clear();
            nextImage_ = 0;
            dcWindows_.clear();
        }
        active_.store(true, std::memory_order_release);
        return S_OK;
    }

    void Shutdown() noexcept {
        std::lock_guard<std::mutex> loadGuard(loadMutex_);
        active_.store(false, std::memory_order_release);
        std::unordered_map<HWND, WindowState> closed;
        {
            std::lock_guard<std::mutex> stateGuard(stateMutex_);
            for(const auto& entry : windows_) {
                if(::IsWindow(entry.first) &&
                   ::GetPropW(entry.first, kRegisteredWindowProperty) == this) {
                    ::RemovePropW(entry.first, kRegisteredWindowProperty);
                }
            }
            windows_.swap(closed);
            topWindows_.clear();
            loaded_.clear();
            dcWindows_.clear();
            config_.reset();
        }
    }

    bool IsActive() const noexcept {
        return active_.load(std::memory_order_acquire);
    }

    HRESULT RegisterWindow(HWND window) {
        if(!IsActive() || !::IsWindow(window)) {
            return E_FAIL;
        }
        wchar_t className[64]{};
        ::GetClassNameW(window, className, ARRAYSIZE(className));
        if(std::wcscmp(className, L"DirectUIHWND") != 0) {
            return E_INVALIDARG;
        }
        ReloadIfChanged();

        // also takes what is let go below, because deleting a picture calls a hooked function that needs the lock.
        std::shared_ptr<ImageAsset> image = ImageFor(window);
        std::vector<std::shared_ptr<ImageAsset>> unused;
        std::lock_guard<std::mutex> stateGuard(stateMutex_);
        if(!config_ || !image) {
            return E_FAIL;
        }
        if(!::SetPropW(window, kRegisteredWindowProperty, this)) {
            const DWORD error = ::GetLastError();
            return HRESULT_FROM_WIN32(error == ERROR_SUCCESS ? ERROR_NOT_ENOUGH_MEMORY : error);
        }
        for(auto entry = windows_.begin(); entry != windows_.end();) {
            if(::IsWindow(entry->first)) {
                ++entry;
            }
            else {
                unused.push_back(std::move(entry->second.image));
                entry = windows_.erase(entry);
            }
        }
        WindowState& state = windows_[window];
        state.image.swap(image);
        state.lastSize = {};
        ::InvalidateRect(window, nullptr, TRUE);
        return S_OK;
    }

    HRESULT UpdateWindow(HWND window) {
        if(!IsActive() || !::IsWindow(window)) {
            return E_FAIL;
        }
        if(::GetPropW(window, kRegisteredWindowProperty) != this) {
            return E_INVALIDARG;
        }
        ReloadIfChanged();
        std::shared_ptr<ImageAsset> image = ImageFor(window);
        std::lock_guard<std::mutex> stateGuard(stateMutex_);
        auto found = windows_.find(window);
        if(found == windows_.end() || !config_ || !image) {
            return E_FAIL;
        }
        found->second.image.swap(image);
        ::InvalidateRect(window, nullptr, TRUE);
        return S_OK;
    }

    void OnWindowDcAcquired(HWND window, HDC dc) noexcept {
        if(!IsActive() || window == nullptr || dc == nullptr) {
            return;
        }
        std::lock_guard<std::mutex> guard(stateMutex_);
        dcWindows_.erase(dc);
        if(windows_.find(window) != windows_.end() &&
           ::IsWindow(window) &&
           ::GetPropW(window, kRegisteredWindowProperty) == this) {
            dcWindows_[dc] = window;
        }
    }

    void OnCompatibleDcCreated(HDC sourceDc, HDC compatibleDc) noexcept {
        if(!IsActive() || sourceDc == nullptr || compatibleDc == nullptr) {
            return;
        }
        std::lock_guard<std::mutex> guard(stateMutex_);
        dcWindows_.erase(compatibleDc);
        if(dcWindows_.size() > 2048) {
            dcWindows_.clear();
        }
        const HWND window = ResolveWindowLocked(sourceDc);
        if(window != nullptr) {
            dcWindows_[compatibleDc] = window;
        }
    }

    void OnDcDeleted(HDC dc) noexcept {
        if(dc == nullptr) {
            return;
        }
        std::lock_guard<std::mutex> guard(stateMutex_);
        dcWindows_.erase(dc);
    }

    void OnFillRect(HDC targetDc, const RECT* paintedRect) noexcept {
        if(!IsActive() || targetDc == nullptr || paintedRect == nullptr) {
            return;
        }

        HWND window = nullptr;
        SIZE previousSize{};
        std::shared_ptr<const ConfigSnapshot> config;
        std::shared_ptr<ImageAsset> image;
        {
            std::lock_guard<std::mutex> guard(stateMutex_);
            window = ResolveWindowLocked(targetDc);
            auto found = windows_.find(window);
            if(found != windows_.end()) {
                const WindowState& state = found->second;
                previousSize = state.lastSize;
                config = config_;
                image = state.image;
            }
        }
        if(window == nullptr || !image || !config || image->memoryDc == nullptr ||
           image->size.cx <= 0 || image->size.cy <= 0) {
            return;
        }

        RECT client{};
        if(!::GetClientRect(window, &client)) {
            return;
        }
        const SIZE windowSize{client.right - client.left, client.bottom - client.top};
        if(windowSize.cx <= 0 || windowSize.cy <= 0) {
            return;
        }
        if(config->settings.position != 0 &&
           (previousSize.cx != windowSize.cx || previousSize.cy != windowSize.cy)) {
            ::InvalidateRect(window, nullptr, TRUE);
        }

        POINT position{};
        SIZE destination = image->size;
        CalculatePlacement(config->settings.position, windowSize, image->size, position, destination);
        if(destination.cx <= 0 || destination.cy <= 0) {
            return;
        }

        const int saved = ::SaveDC(targetDc);
        if(saved == 0) {
            return;
        }
        const int clipResult = ::IntersectClipRect(targetDc, paintedRect->left, paintedRect->top,
            paintedRect->right, paintedRect->bottom);
        if(clipResult == NULLREGION || clipResult == ERROR) {
            ::RestoreDC(targetDc, saved);
            return;
        }
        const BLENDFUNCTION blend{AC_SRC_OVER, 0, config->settings.alpha, AC_SRC_ALPHA};
        {
            std::lock_guard<std::mutex> drawGuard(image->drawMutex);
            ::AlphaBlend(targetDc, position.x, position.y, destination.cx, destination.cy,
                image->memoryDc, 0, 0, image->size.cx, image->size.cy, blend);
        }
        ::RestoreDC(targetDc, saved);

        std::lock_guard<std::mutex> guard(stateMutex_);
        auto found = windows_.find(window);
        if(found != windows_.end()) {
            found->second.lastSize = windowSize;
        }
    }

private:
    HWND ResolveWindowLocked(HDC dc) {
        const auto mapped = dcWindows_.find(dc);
        if(mapped != dcWindows_.end()) {
            if(windows_.find(mapped->second) != windows_.end() && ::IsWindow(mapped->second) &&
               ::GetPropW(mapped->second, kRegisteredWindowProperty) == this) {
                return mapped->second;
            }
            dcWindows_.erase(mapped);
        }

        HWND candidate = ::WindowFromDC(dc);
        for(int depth = 0; candidate != nullptr && depth < 8; ++depth) {
            if(windows_.find(candidate) != windows_.end() &&
               ::GetPropW(candidate, kRegisteredWindowProperty) == this) {
                return candidate;
            }
            candidate = ::GetParent(candidate);
        }
        return nullptr;
    }

    static std::shared_ptr<const ConfigSnapshot> BuildSnapshot(const Settings& settings) {
        auto snapshot = std::make_shared<ConfigSnapshot>();
        snapshot->settings = settings;
        if(FileExists(settings.file) && IsSupportedImage(settings.file)) {
            snapshot->images.push_back(settings.file);
        }
        snapshot->folderStart = snapshot->images.size();
        if(settings.cycle) {
            EnumerateImages(settings.folder, snapshot->images);
        }
        return snapshot;
    }

    void ReloadIfChanged() {
        const Settings settings = ReadSettings();
        // turning it on or off needs a restart of explorer.
        if(!settings.enabled) {
            return;
        }
        std::lock_guard<std::mutex> loadGuard(loadMutex_);
        {
            std::lock_guard<std::mutex> guard(stateMutex_);
            if(!config_ || config_->settings == settings) {
                return;
            }
        }
        std::shared_ptr<const ConfigSnapshot> replacement = BuildSnapshot(settings);
        if(replacement->images.empty()) {
            return;
        }
        std::vector<HWND> changed;
        {
            std::lock_guard<std::mutex> guard(stateMutex_);
            config_ = std::move(replacement);
            topWindows_.clear();
            nextImage_ = 0;
            for(auto& entry : windows_) {
                changed.push_back(entry.first);
            }
        }
        for(const HWND entry : changed) {
            if(!::IsWindow(entry)) {
                continue;
            }
            std::shared_ptr<ImageAsset> image = ImageFor(entry);
            {
                std::lock_guard<std::mutex> guard(stateMutex_);
                auto found = windows_.find(entry);
                if(found == windows_.end() || !image) {
                    continue;
                }
                found->second.image.swap(image);
            }
            ::InvalidateRect(entry, nullptr, TRUE);
        }
    }

    // loads a picture only when a window shows it. windows with the same one share it.
    // must be called without stateMutex_, because loading calls functions that are hooked and need it.
    std::shared_ptr<ImageAsset> ImageFor(HWND window) {
        std::shared_ptr<const ConfigSnapshot> config;
        std::size_t index = 0;
        {
            std::lock_guard<std::mutex> guard(stateMutex_);
            if(!config_ || config_->images.empty()) {
                return {};
            }
            config = config_;
            index = SelectImageIndex(*config, window);
        }
        // files that can't be read are left out.
        for(std::size_t tried = 0; tried < config->images.size(); ++tried) {
            const std::wstring& file = config->images[(index + tried) % config->images.size()];
            const std::wstring key = ToLower(file);
            {
                std::lock_guard<std::mutex> guard(stateMutex_);
                auto found = loaded_.find(key);
                if(found != loaded_.end()) {
                    if(std::shared_ptr<ImageAsset> image = found->second.lock()) {
                        return image;
                    }
                }
            }
            if(std::shared_ptr<ImageAsset> image = LoadImage(file)) {
                std::lock_guard<std::mutex> guard(stateMutex_);
                loaded_[key] = image;
                return image;
            }
        }
        return {};
    }

    // explorer makes a new list for most folders, so the window around it remembers its picture.
    std::size_t NextImageFor(HWND window, std::size_t count) {
        for(auto entry = topWindows_.begin(); entry != topWindows_.end();) {
            entry = ::IsWindow(entry->first) ? std::next(entry) : topWindows_.erase(entry);
        }
        const HWND top = ::GetAncestor(window, GA_ROOT);
        auto found = topWindows_.find(top);
        if(found == topWindows_.end()) {
            found = topWindows_.emplace(top, nextImage_++).first;
        }
        return found->second % count;
    }

    std::size_t SelectImageIndex(const ConfigSnapshot& config, HWND window) {
        if(config.settings.cycle && config.images.size() > config.folderStart) {
            return config.folderStart + NextImageFor(window, config.images.size() - config.folderStart);
        }
        return 0;
    }

    static void CalculatePlacement(int mode, const SIZE& window, const SIZE& image,
                                   POINT& position, SIZE& destination) {
        destination = image;
        switch(mode) {
            case 0:
                position = {0, 0};
                break;
            case 1:
                position = {window.cx - image.cx, 0};
                break;
            case 2:
                position = {0, window.cy - image.cy};
                break;
            case 3:
                position = {window.cx - image.cx, window.cy - image.cy};
                break;
            case 4:
                position = {(window.cx - image.cx) / 2, (window.cy - image.cy) / 2};
                break;
            case 5:
                position = {0, 0};
                destination = window;
                break;
            case 6: {
                const double scaleX = static_cast<double>(window.cx) / image.cx;
                const double scaleY = static_cast<double>(window.cy) / image.cy;
                const double scale = scaleX > scaleY ? scaleX : scaleY;
                const LONG scaledWidth = static_cast<LONG>(image.cx * scale + 0.5);
                const LONG scaledHeight = static_cast<LONG>(image.cy * scale + 0.5);
                destination.cx = scaledWidth > 0 ? scaledWidth : 1;
                destination.cy = scaledHeight > 0 ? scaledHeight : 1;
                position.x = (window.cx - destination.cx) / 2;
                position.y = (window.cy - destination.cy) / 2;
                break;
            }
            default:
                position = {window.cx - image.cx, window.cy - image.cy};
                break;
        }
    }

    std::atomic<bool> active_{false};
    std::mutex stateMutex_;
    std::mutex loadMutex_;
    std::unordered_map<HWND, WindowState> windows_;
    std::unordered_map<HDC, HWND> dcWindows_;
    std::shared_ptr<const ConfigSnapshot> config_;
    std::unordered_map<std::wstring, std::weak_ptr<ImageAsset>> loaded_;
    // which picture every explorer window has got, and the one for the next window.
    std::unordered_map<HWND, std::size_t> topWindows_;
    std::size_t nextImage_ = 0;
};

Renderer& GetRenderer() {
    // Explicit Shutdown releases GDI objects before the DLL is unloaded. The tiny
    // coordinator intentionally survives to avoid destructor work under loader lock.
    static Renderer* renderer = new Renderer();
    return *renderer;
}

std::wstring ReadString(const wchar_t* name) {
    std::vector<wchar_t> buffer(32768, L'\0');
    DWORD size = static_cast<DWORD>(buffer.size() * sizeof(wchar_t));
    if(::RegGetValueW(HKEY_CURRENT_USER, kSettingsKey, name, RRF_RT_REG_SZ, nullptr, buffer.data(), &size) != ERROR_SUCCESS) {
        return {};
    }
    return buffer.data();
}

int ReadNumber(const wchar_t* name, int fallback, int minimum, int maximum) {
    DWORD value = 0;
    DWORD size = sizeof(value);
    if(::RegGetValueW(HKEY_CURRENT_USER, kSettingsKey, name, RRF_RT_REG_DWORD, nullptr, &value, &size) != ERROR_SUCCESS) {
        return fallback;
    }
    return (std::min)((std::max)(static_cast<int>(value), minimum), maximum);
}

}  // namespace

Settings ReadSettings() {
    Settings settings;
    settings.enabled = ReadNumber(L"UseBackgroundPicture", 0, 0, 1) != 0;
    settings.file = ReadString(L"BackgroundPictureFile");
    settings.position = ReadNumber(L"BackgroundPicturePosition", 3, 0, 6);
    settings.alpha = static_cast<BYTE>(::MulDiv(ReadNumber(L"BackgroundPictureOpacity", 100, 0, 100), 255, 100));
    settings.cycle = ReadNumber(L"CycleBackgroundPictures", 0, 0, 1) != 0;
    settings.folder = ReadString(L"BackgroundPictureFolder");
    return settings;
}

HRESULT Initialize() {
    try {
        return GetRenderer().Initialize();
    }
    catch(const std::bad_alloc&) {
        return E_OUTOFMEMORY;
    }
    catch(...) {
        return E_FAIL;
    }
}

void Shutdown() noexcept {
    GetRenderer().Shutdown();
}

bool IsActive() noexcept {
    return GetRenderer().IsActive();
}

HRESULT RegisterWindow(HWND window, const wchar_t*) {
    try {
        return GetRenderer().RegisterWindow(window);
    }
    catch(const std::bad_alloc&) {
        return E_OUTOFMEMORY;
    }
    catch(...) {
        return E_FAIL;
    }
}

HRESULT UpdateWindow(HWND window, const wchar_t*) {
    try {
        return GetRenderer().UpdateWindow(window);
    }
    catch(const std::bad_alloc&) {
        return E_OUTOFMEMORY;
    }
    catch(...) {
        return E_FAIL;
    }
}

void OnCompatibleDcCreated(HDC sourceDc, HDC compatibleDc) noexcept {
    GetRenderer().OnCompatibleDcCreated(sourceDc, compatibleDc);
}

void OnWindowDcAcquired(HWND window, HDC dc) noexcept {
    GetRenderer().OnWindowDcAcquired(window, dc);
}

void OnDcDeleted(HDC dc) noexcept {
    GetRenderer().OnDcDeleted(dc);
}

void OnFillRect(HDC targetDc, const RECT* paintedRect) noexcept {
    GetRenderer().OnFillRect(targetDc, paintedRect);
}

}  // namespace background
}  // namespace qttabbar
