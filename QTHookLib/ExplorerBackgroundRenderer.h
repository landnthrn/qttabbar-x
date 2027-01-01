#pragma once

#include <windows.h>

#include <string>

namespace qttabbar {
namespace background {

// the picture behind the files, as chosen in the options.
struct Settings {
    bool enabled = false;
    std::wstring file;
    std::wstring folder;
    int position = 3;
    BYTE alpha = 255;
    bool cycle = false;

    bool operator==(const Settings& other) const {
        return enabled == other.enabled && file == other.file && folder == other.folder &&
            position == other.position && alpha == other.alpha && cycle == other.cycle;
    }
};

Settings ReadSettings();

HRESULT Initialize();
void Shutdown() noexcept;
bool IsActive() noexcept;

HRESULT RegisterWindow(HWND window, const wchar_t* path);
HRESULT UpdateWindow(HWND window, const wchar_t* path);

void OnWindowDcAcquired(HWND window, HDC dc) noexcept;
void OnCompatibleDcCreated(HDC sourceDc, HDC compatibleDc) noexcept;
void OnDcDeleted(HDC dc) noexcept;
void OnFillRect(HDC targetDc, const RECT* paintedRect) noexcept;

}  // namespace background
}  // namespace qttabbar
