## QTTabBar-X 1.7.0 - Starting point of this fork

**Note:**
>*A few of these changes are toward the ported work of [akaydev-coder's fork](https://github.com/akaydev-coder/qttabbar_native_enhanced) which is of an older state than the current [fork by indiff](https://github.com/indiff/qttabbar) which doesn't include Akay's changes. 
>Incase a few changelogs below seem contradicting in that regard since this repo is forked from indiff, that is why.*

### New

- Modernized options window, menus, tab switcher and Create New Group window
- Tab Manager, a plugin to reorder, clone, group, move or close several tabs at once
- Choose light, dark or system default, your own accent color, and rounded or boxy buttons
- Redesigned tabs, with the original look still optional
- Drag tabs onto the tab bar of another window
- More choices in Add to Group: this tab, all, all locked or all unlocked tabs
- Drag, multi-select and sort in the option lists, and set shortcuts by pressing the keys
- Groups remember locked tabs, can be duplicated, and let you pick which tabs go into a new one
- Tab styles: boxes, rounded boxes, rounded tops and pills, each with an optional outline or underline
- Tab colors in the tab right-click menu, now offers eight styles and ability to set custom colors
- Colors and images for tabs, the tab bar, the Button Bar and its buttons. Colors can be solid or fade in four directions
- Custom colors for the active, hovered and inactive tab, and for the text and its shadow
- Custom icons for new tab, close, lock, folder menu, back, forward, and the new tab and new window buttons in menus
- A color picker with opacity
- Fluent Glass (by [Akay Devel Coder](https://github.com/akaydev-coder)) now included but has been renamed to 'title bar extension'
- Title bar extension *(previously known as Fluent Glass)* settings are now in the Appearance page of QTB options window
- Background picture settings in the Appearance page, no more editing `config.ini`
- Windows 11 support, using Explorer's own tabs (based on the work of [indiff](https://github.com/indiff/qttabbar))
- Command Prompt and PowerShell in the tab menu, with admin versions when holding Shift and ability to set custom commands & arguments to launch with.
- Copy folder name in the tab menu
- Move a tab to the start or end from the tab menu
- Batch Rename, a plugin to rename many files and folders at once, with undo. Off by default
- Search the whole PC from the search box using [Everything Searcher](https://www.voidtools.com). Off by default
- PDF, Word and Excel previews in tooltips
- Zip files open in subfolder hover tree menus
- Remove a group by right-clicking it in the Groups context menu
- Option to center the icon and name of a tab together
- Folder of background pictures, where each new window shows the next one
- Legit functionality for importing settings instead of prompting users to install an exported `.reg`

### Changed

- Name of this fork is now QTTabBar-X. Previous user settings are preserved
- Locked tabs no longer have a close button
- Merging duplicate tabs when restoring is now optional
- A window closes when its only tab is moved to another window
- New order of the pages in QTB settings and options in right-click context menus of tabs
- New plugin icons
- New default state of the button bar
- Tabs get bigger on high-resolution screens, optional
- Preview tooltips are dark in dark mode
- Fluent Glass (by [Akay Devel Coder](https://github.com/akaydev-coder)) has been renamed to 'Title bar extension'
- Title bar extension *(previously known as Fluent Glass)* and auto text color are off by default
- Names of tabs are aligned to the left by default
- Simpler close and folder menu icons
- Hovered icons grow a little instead of showing a white box behind them
- No pre-set background picture by default. Optionally set one in the Appearance page

### Fixed

- Explorer windows not showing as open on the taskbar 
- Ctrl+click being easily mistaken as a drag 
- Taskbar previews of tabs still showing when their meant to be disabled 
- Holding shift while naming a group or app would start setting a hotkey 
- 'Show / hide folder memo' not closing it when toggled to
- Open CMD in folders with & in their name resulting in CMD opening at a drive's root
- Plugins getting disabled when a C++ plugin is installed 
- Unreadable plugin names and texts that weren't in English
- Dragging a tab out moves it instead of copying it, and only opens once you let go
- Number boxes in the options not accepting what is typed
