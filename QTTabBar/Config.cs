/* File Info 
 * Author:      indiff
 * CreateTime:  2021/1/5����1:58:08
 * LastEditor:  indiff
 * ModifyTime:  2021/8/28����7:47:22
 * Description: 
*/
//    This file is part of QTTabBar, a shell extension for Microsoft
//    Windows Explorer.
//    Copyright (C) 2007-2024  Quizo, Paul Accisano, indiff
//
//    QTTabBar is free software: you can redistribute it and/or modify
//    it under the terms of the GNU General Public License as published by
//    the Free Software Foundation, either version 3 of the License, or
//    (at your option) any later version.
//
//    QTTabBar is distributed in the hope that it will be useful,
//    but WITHOUT ANY WARRANTY; without even the implied warranty of
//    MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
//    GNU General Public License for more details.
//
//    You should have received a copy of the GNU General Public License
//    along with QTTabBar.  If not, see <http://www.gnu.org/licenses/>.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Reflection;
using System.Text;
using System.Linq;
using System.Windows.Forms;
using Microsoft.Win32;
using Padding = System.Windows.Forms.Padding;
using Key = System.Windows.Forms.Keys;

namespace QTTabBarLib {

     // Wrapper class to get around  Font serialization stupidity
    [Serializable]
    public class XmlSerializableFont {
        public string FontName { get; set; }
        public float FontSize { get; set; }
        public FontStyle FontStyle { get; set; }

        public static XmlSerializableFont FromFont(Font font) {
            return font == null ? null : new XmlSerializableFont
                    {FontName = font.Name, FontSize = font.Size, FontStyle = font.Style};
        }

        public Font ToFont() {
            return ToFont(this);
        }

        public static Font ToFont(XmlSerializableFont xmlSerializableFont) {
            try {
                return new Font(
                        xmlSerializableFont.FontName,
                        xmlSerializableFont.FontSize,
                        xmlSerializableFont.FontStyle);
            }
            catch(ArgumentException) {
                return (Font)Control.DefaultFont.Clone();
            }
        }
    }

   /* 
    * @����: ��ǩλ��
    */     
    public enum TabPos {
        Rightmost,
        Right,
        Left,
        Leftmost,
        LastActive,
    }

   /* 
    * @����: ����ģʽ
    */   
    public enum StretchMode {
        Full,
        Real,
        Tile,
        Fill,   // as big as needed, without distorting it. what sticks out is cut off.
    }

    public enum TabDropDefaultEffect {
        SystemDefault,
        Copy,
        Move,
        Link,
    }

    public enum TabDropHoverAction {
        None,
        SelectTab,
        ShowSubfolderMenu,
    }

   /* 
    * @����: ����Ŀ��
    */   
    public enum MouseTarget {
        Anywhere,
        Tab,
        TabBarBackground,
        FolderLink,
        ExplorerItem,
        ExplorerBackground,
        Breadcrumbs
    }

   /* 
    * @����: �����
    */  
    [Flags]
    public enum MouseChord {
        None    =   0,
        Shift   =   1,
        Ctrl    =   2,
        Alt     =   4,
        Left    =   8,
        Right   =  16,
        Middle  =  32,
        Double  =  64,
        X1      = 128,
        X2      = 256,
    }

    /* 
    * @����: �󶨶���
    */  
    // WARNING
    // reordering these will break existing settings.
    public enum BindAction
    {
        GoBack = 0,
        GoForward,
        GoFirst,
        GoLast,
        NextTab,
        PreviousTab,
        FirstTab,
        LastTab,
        SwitchToLastActivated,
        NewTab,
        NewWindow,
        MergeWindows,
        CloseCurrent,
        CloseAllButCurrent,
        CloseLeft,
        CloseRight,
        CloseWindow,
        RestoreLastClosed,
        CloneCurrent,
        TearOffCurrent,
        LockCurrent,
        LockAll,
        BrowseFolder,
        CreateNewGroup,
        /***** add by indiff end *****/
       // AddToGroup,  // ��������ǩ�� �� ����һ���²���������
        ShowOptions,
        ShowToolbarMenu,
        ShowTabMenuCurrent,
        ShowGroupMenu,
        ShowUserAppsMenu,
        ShowRecentTabsMenu,
        ShowRecentFilesMenu,
        NewFile,
        NewFolder,
        CopySelectedPaths,
        CopySelectedNames,
        CopyCurrentFolderPath,
        CopyCurrentFolderName,
        ChecksumSelected,
        ToggleTopMost,
        TransparencyPlus,
        TransparencyMinus,
        FocusFileList,
        FocusSearchBarReal,
        FocusSearchBarBBar,
        ShowSDTSelected,
        SendToTray,
        FocusTabBar,
        SortTabsByName,
        SortTabsByPath,
        SortTabsByActive,

        KEYBOARD_ACTION_COUNT,
        // Mouse-only from here on down

        Nothing = QTUtility.FIRST_MOUSE_ONLY_ACTION,
        UpOneLevel,
        Refresh,
        Paste,
        Maximize,
        Minimize,

        // Item Actions
        ItemOpenInNewTab,
        ItemOpenInNewTabNoSel,
        ItemOpenInNewWindow,
        ItemCut,
        ItemCopy,
        ItemDelete,
        ItemProperties,
        CopyItemPath,
        CopyItemName,
        ChecksumItem,

        // Tab Actions
        CloseTab,
        CloseLeftTab,
        CloseRightTab,
        UpOneLevelTab, //hmm
        LockTab,
        ShowTabMenu,
        TearOffTab,
        CloneTab,
        CopyTabPath,
        TabProperties,
        ShowTabSubfolderMenu,
        CloseAllButThis,

        /******* add by indiff start *****/
        // add by indiff 2012 08 10
        OpenCmd
        ,
        ItemsOpenInNewTabNoSel //add bool indiff 2012 08 12
            /***** add by indiff end *****/

          /******* add by indiff start *****/
            // add by indiff 2019 12 16 19:27
        , SortTab 
        , TurnOffRepeat
        //add bool indiff 2019 12 16 19:27
        , KEYBOARD_ACTION_COUNT2
    }

    [Serializable]
    public class Config {
		// Shortcuts to the loaded config, for convenience.
        public static _Window Window    { get { return ConfigManager.LoadedConfig.window; } }	/*������Ϊ*/
        public static _Tabs Tabs        { get { return ConfigManager.LoadedConfig.tabs; } }		/*��ǩ��Ϊ*/
        public static _Tweaks Tweaks    { get { return ConfigManager.LoadedConfig.tweaks; } }	/*��������*/
        public static _Tips Tips        { get { return ConfigManager.LoadedConfig.tips; } }		/*Ԥ����ʾ*/
        public static _Misc Misc        { get { return ConfigManager.LoadedConfig.misc; } }		/*����ѡ��*/
        public static _Skin Skin        { get { return ConfigManager.LoadedConfig.skin; } }		/*��ǩ���*/
        public static _DragDrop DragDrop { get { return ConfigManager.LoadedConfig.dragdrop; } }
        public static _BBar BBar        { get { return ConfigManager.LoadedConfig.bbar; } }		/*��ťѡ��*/
        public static _Mouse Mouse      { get { return ConfigManager.LoadedConfig.mouse; } }	/*������*/
        public static _Keys Keys        { get { return ConfigManager.LoadedConfig.keys; } }		/*��ݲ���*/
        public static _Plugin Plugin    { get { return ConfigManager.LoadedConfig.plugin; } }	/*�������*/
        public static _Lang Lang        { get { return ConfigManager.LoadedConfig.lang; } }		/*��������*/
        public static _Desktop Desktop { get { return ConfigManager.LoadedConfig.desktop; } }   /*������Ϣ*/

        public _Window window   { get; set; }
        public _Tabs tabs       { get; set; }
        public _Tweaks tweaks   { get; set; }
        public _Tips tips       { get; set; }
        public _Misc misc       { get; set; }
        public _Skin skin       { get; set; }
        public _DragDrop dragdrop { get; set; }
        public _BBar bbar       { get; set; }
        public _Mouse mouse     { get; set; }
        public _Keys keys       { get; set; }
        public _Plugin plugin   { get; set; }
        public _Lang lang       { get; set; }
        public _Desktop desktop { get; set; }

        public Config() {
            window = new _Window();
            tabs = new _Tabs();
            tweaks = new _Tweaks();
            tips = new _Tips();
            misc = new _Misc();
            skin = new _Skin();
            dragdrop = new _DragDrop();
            bbar = new _BBar();
            mouse = new _Mouse();
            keys = new _Keys();
            plugin = new _Plugin();
            lang = new _Lang();
            desktop = new _Desktop();
        }

        [Serializable]
        public class _Window {
            public bool CaptureNewWindows        { get; set; }
            public bool CaptureWeChatSelection   { get; set; } // �Ƿ񲶻�΢�š�qq�������Ĵ��ļ�ѡ��״̬
            public bool RestoreSession           { get; set; }
            public bool RestoreOnlyLocked        { get; set; }
            public bool MergeDuplicateTabs       { get; set; }
            public bool CloseBtnClosesUnlocked   { get; set; }
            public bool CloseBtnClosesSingleTab  { get; set; }
            public bool TrayOnClose              { get; set; }
            public bool TrayOnMinimize           { get; set; }
            public bool AutoHookWindow           { get; set; }
            public bool AutoEnableExperimental   { get; set; } // attach to every window on Windows 11, see AutoLoader
            public bool ShowFailNavMsg           { get; set; } // SHOW_FAIL_NAV_MSG
           
            public byte[] DefaultLocation        { get; set; }

            public _Window() {
              /*  CaptureNewWindows = false;
                RestoreSession = false;
                RestoreOnlyLocked = false;
                CloseBtnClosesSingleTab = true;
                CloseBtnClosesUnlocked = false;
                TrayOnClose = false;
                TrayOnMinimize = false;*/

                /* qwop's default value. */
                CaptureNewWindows = true;
                if (QTUtility.IsThanWin11)
                {
                    CaptureWeChatSelection = false;
                }
                else
                {
                    CaptureWeChatSelection = true;
                }
                
                RestoreSession = true;
                RestoreOnlyLocked = false;
                MergeDuplicateTabs = true;
                CloseBtnClosesUnlocked = false;
                CloseBtnClosesSingleTab = true;
                TrayOnClose = false;
                TrayOnMinimize = false;
                // Ĭ�Ϲر��Զ�����hook
                AutoHookWindow = false;
                AutoEnableExperimental = false;
  //              string idl = Environment.OSVersion.Version >= new Version(6, 1)
  //                       ? "::{031E4825-7B94-4DC3-B131-E946B44C8DD5}"  // Libraries
  //                     : "::{20D04FE0-3AEA-1069-A2D8-08002B30309D}"; // Computer
                string idl = "::{20D04FE0-3AEA-1069-A2D8-08002B30309D}"; // �ҵĵ��ԣ� Ĭ�ϴ�
                using(IDLWrapper w = new IDLWrapper(idl)) {
                    DefaultLocation = w.IDL;
                }
                // ����ʾ����ʧ�ܵ���ʾ��
                ShowFailNavMsg = false;
            }
        }

        [Serializable]
        public class _Tabs {
            public TabPos NewTabPosition         { get; set; }
            public TabPos NextAfterClosed        { get; set; }
            public bool ActivateNewTab           { get; set; }
            public bool NeverOpenSame            { get; set; }
            public bool RenameAmbTabs            { get; set; }
            public bool DragOverTabOpensSDT      { get; set; }
            public bool ShowFolderIcon           { get; set; }
            public bool ShowSubDirTipOnTab       { get; set; }
            public bool ShowDriveLetters         { get; set; }
            public bool ShowCloseButtons         { get; set; }
            public bool CloseBtnsWithAlt         { get; set; }
            public bool CloseBtnsOnHover         { get; set; }
            public bool ShowNavButtons           { get; set; }
            public bool NavButtonsOnRight        { get; set; }
            public bool MultipleTabRows          { get; set; }
            public bool ActiveTabOnBottomRow     { get; set; }
            public bool NeedPlusButton           { get; set; }
            public bool TabSwitchAnimation       { get; set; }

            public _Tabs() {
               /* NewTabPosition = TabPos.Rightmost;
                NextAfterClosed = TabPos.LastActive;
                ActivateNewTab = true;
                NeverOpenSame = true;
                RenameAmbTabs = false;
                DragOverTabOpensSDT = false;
                ShowFolderIcon = true;
                ShowSubDirTipOnTab = true;
                ShowDriveLetters = false;
                ShowCloseButtons = false;
                CloseBtnsWithAlt = false;
                CloseBtnsOnHover = false;
                ShowNavButtons = false;
                MultipleTabRows = true;
                ActiveTabOnBottomRow = true;*/

                /* qwop's default's value.*/
                NewTabPosition = TabPos.Rightmost;  // �±�ǩ�����Ҳ�
                NextAfterClosed = TabPos.LastActive; // �رձ�ǩʱ���л���
                ActivateNewTab = true;  // �Ƿ������л����±�ǩ
                NeverOpenSame = true;   //  �����±�ǩ
                RenameAmbTabs = true;  // ģ����������ǩ
                DragOverTabOpensSDT = false; // ��ק��ǩ��Ĳ���
                ShowFolderIcon = true;  // ��ʾ������ͼ��
                ShowSubDirTipOnTab = false;  // ���ļ�����ʾ�ӱ�ǩ
                ShowDriveLetters = false; // ��ʾ�������ַ�
                ShowCloseButtons = true;  // ��ʾ�رհ�ť
                CloseBtnsWithAlt = false; // ֻ��alt��ס���йر�
                CloseBtnsOnHover = false;  // ����������ر�
                ShowNavButtons = false;  // �ڱ�ǩ��ʾ������ť (	(Ĭ�����ùرհ�ť��ʾ)��ǩ���Ҳ��������ť�ܷ�����һ��ѡ���Կ����Ƿ�ȥ���ء�#28��
                NavButtonsOnRight = true; // �����ұ�
                MultipleTabRows = true; // �������б�ǩ
                ActiveTabOnBottomRow = false; // ʼ�ս����ǩ���ڵײ���
                NeedPlusButton = true; // �Ƿ���ʾ��ɫ������ǩ��ť
                TabSwitchAnimation = false;
            }
        }

        [Serializable]
        public class _DragDrop {
            public bool TabDragSourceEnabled { get; set; }
            public bool TabDragSourceCreatesWindow { get; set; }
            public bool TabLeavesWindow { get; set; }
            public bool TabDropTargetEnabled { get; set; }
            public TabDropDefaultEffect TabDropDefaultEffect { get; set; }
            public TabDropHoverAction TabDropHoverAction { get; set; }
            public int TabDropHoverTime { get; set; }
            public bool TabDropAcceptSameTabBar { get; set; }
            public bool TabBarDropTargetEnabled { get; set; }
            public bool TabBarDropAcceptSameTabBar { get; set; }
            public bool TabBarDropAllowDuplicate { get; set; }

            public _DragDrop() {
                TabDragSourceEnabled = true;
                TabDragSourceCreatesWindow = true;
                TabLeavesWindow = true;
                TabDropTargetEnabled = true;
                TabDropDefaultEffect = TabDropDefaultEffect.SystemDefault;
                TabDropHoverAction = TabDropHoverAction.ShowSubfolderMenu;
                TabDropHoverTime = 700;
                TabDropAcceptSameTabBar = true;
                TabBarDropTargetEnabled = true;
                TabBarDropAcceptSameTabBar = true;
                TabBarDropAllowDuplicate = true;
            }
        }

        [Serializable]
        public class _Tweaks {
            public bool AlwaysShowHeaders        { get; set; }
            public bool KillExtWhileRenaming     { get; set; }
            public bool RedirectLibraryFolders   { get; set; }
            public bool F2Selection              { get; set; }
            public bool WrapArrowKeySelection    { get; set; }
            public bool BackspaceUpLevel         { get; set; }
            public bool HorizontalScroll         { get; set; }
            public bool ForceSysListView         { get; set; }
            public bool ToggleFullRowSelect      { get; set; }
            public bool DetailsGridLines         { get; set; }
            public bool AlternateRowColors       { get; set; }
            public Color AltRowBackgroundColor   { get; set; }
            public Color AltRowForegroundColor   { get; set; }

            public _Tweaks() {
               /* AlwaysShowHeaders = !QTUtility.IsXP && !QTUtility.IsWin7;
                KillExtWhileRenaming = true;
                RedirectLibraryFolders = false;
                F2Selection = true;
                WrapArrowKeySelection = false;
                BackspaceUpLevel = QTUtility.IsXP;
                HorizontalScroll = true;
                ForceSysListView = false;
                ToggleFullRowSelect = false;
                DetailsGridLines = false;
                AlternateRowColors = false;
                AltRowForegroundColor = SystemColors.WindowText;
                AltRowBackgroundColor = QTUtility2.MakeColor(0xfaf5f1); */

                /* qwop's default value.*/
                if (QTUtility.IsWin7)
                {
                    AlwaysShowHeaders = true;  // ��ʾ�б���
                }
                else {
                    AlwaysShowHeaders = false;  // ��ʾ�б���
                }
                
                RedirectLibraryFolders = false; // ʹ�ÿ��ļ���
                KillExtWhileRenaming = true;  // ������ʱ�򣬲�ʹ����չ��
                F2Selection = false; // ����F2����������ѡ��
                WrapArrowKeySelection = true; // ʹ�ü�ͷ��ʱ����ѡ���ļ���
                BackspaceUpLevel = true;  // backupspace ���ص���һ��Ŀ¼
                HorizontalScroll = true;  // ͬʱ��סshift����ˮƽ����
                ForceSysListView = false; // ���þɰ��б���ͼ�ؼ�
                ToggleFullRowSelect = QTUtility.IsXP; // ��ϸ��ͼѡ������
                DetailsGridLines = false;  // ������
                AlternateRowColors = false;// ��������ɫ
                AltRowForegroundColor = SystemColors.WindowText; // ǰ��ɫ
                AltRowBackgroundColor = QTUtility2.MakeColor(0xfaf5f1); // ����ɫ
            }
        }

        [Serializable]
        public class _Tips {
            public bool ShowSubDirTips           { get; set; }
            public bool SubDirTipsPreview        { get; set; }
            public bool SubDirTipsFiles          { get; set; }
            public bool SubDirTipsArchives       { get; set; }
            public bool SubDirTipsWithShift      { get; set; }
            public bool ShowTooltipPreviews      { get; set; }
            public bool ShowPreviewsWithShift    { get; set; }
            public bool ShowPreviewInfo          { get; set; }
            public bool ShowDetailedTooltip      { get; set; }
            public int PreviewMaxWidth           { get; set; }
            public int PreviewMaxHeight          { get; set; }
            public int PreviewDelay              { get; set; }
            public int PreviewOpacity            { get; set; }
            public int PreviewCacheCapacity      { get; set; }
            public bool ShowDocumentPreviews     { get; set; }
            public bool KeepDocumentPreviewsOpen { get; set; }
            public Font PreviewFont              { get; set; }
            public List<string> TextExt          { get; set; }
            public List<string> ImageExt         { get; set; }
            public List<string> VideoExt         { get; set; }
            
            public _Tips() {
                /*ShowSubDirTips = true;
                 SubDirTipsPreview = true;
                 SubDirTipsFiles = true;
                 SubDirTipsWithShift = false;
                 ShowTooltipPreviews = true;
                 ShowPreviewsWithShift = false;
                 ShowPreviewInfo = true;
                 PreviewMaxWidth = 512;
                 PreviewMaxHeight = 256;
                 PreviewFont = Control.DefaultFont;
                 TextExt = new List<string> {".txt", ".ini", ".inf" ,".cs", ".log", ".js", ".vbs"};
                 ImageExt = ThumbnailTooltipForm.MakeDefaultImgExts();*/

                ShowSubDirTips = true;  // �Ƿ���ʾ��Ŀ¼��ʾ
                SubDirTipsPreview = true;  // ��Ŀ¼��ʾԤ��
                SubDirTipsFiles = true;  // ��Ŀ¼��ʾ�ļ�
                SubDirTipsWithShift = false ; // ����shift��������ʾ��Ŀ¼
                ShowTooltipPreviews = true;  
                ShowPreviewInfo = true; // �����ļ�Ԥ��
                ShowDetailedTooltip = false;
                ShowPreviewsWithShift = true; // ����shift������, �����ļ�Ԥ��
                
                // Ԥ���Ŀ���
                SubDirTipsArchives = true;
                ShowDocumentPreviews = true;
                PreviewMaxWidth = 600;
                PreviewMaxHeight = 400;
                PreviewDelay = 300;
                PreviewOpacity = 100;
                PreviewCacheCapacity = 128;
                //  PreviewMaxWidth = 512;
                // PreviewMaxHeight = 256;
                //  ��������
                PreviewFont = Control.DefaultFont;
                PreviewFont = new Font(Control.DefaultFont.FontFamily, 9f);
                // �ı�������չ�� ���� yml yaml �ļ�֧��
                TextExt = new List<string> { 
                    ".txt",".rtf"
                    ,".ini", ".inf",".properties", ".ruleset", ".settings"
                    ,".cs", ".log"
                    ,".js", ".vbs", ".bat", ".cmd", ".sh"
                    ,".c",".cpp",".cc",".h", ".rc"
                    ,".xml"
                    ,".yml",".yaml"
                    ,".htm",".html",".mht",".mhtml", ".shtml", ".hta"
                    ,".HxT",".HxC",".hhc",".hhk", ".hhp"
                    ,".java"
                    ,".sql"
                    ,".csv"
                    ,".md" 

                    ,".m" 
                    ,".reg" 

                    ,".wxl" 
                    ,".wxs" 
                    
                    ,".py", ".rb"
                    ,".jsp", ".asp", ".php",".aspx"
                    ,".resx",".xaml",  ".config", ".manifest", ".csproj", ".vbproj"
                };
                // ����Ĭ�ϵ�ͼ����չ��
                ImageExt = ThumbnailTooltipForm.MakeDefaultImgExts();
                VideoExt = ThumbnailTooltipForm.MakeDefaultVideoExts();
            }
        }

        [Serializable]
        public class _Misc {
            public bool TaskbarThumbnails        { get; set; }
            public bool KeepHistory              { get; set; }
            public int TabHistoryCount           { get; set; }
            public bool KeepRecentFiles          { get; set; }
            public int FileHistoryCount          { get; set; }
            public int NetworkTimeout            { get; set; }
            public bool AutoUpdate               { get; set; }
            public bool SoundBox { get; set; }
            public bool EnableLog { get; set; }
            public string CmdCommand { get; set; }
            public string PowerShellCommand { get; set; }

            public _Misc() {
                CmdCommand = OpenHere.DefaultCmd;
                PowerShellCommand = OpenHere.DefaultPowerShell;
                TaskbarThumbnails = false;
                KeepHistory = true;
                TabHistoryCount = 15;
                KeepRecentFiles = true;
                FileHistoryCount = 15;
                NetworkTimeout = 0;
                AutoUpdate = true;
                // Ĭ�Ϲر���������
                SoundBox = false;
                // Ĭ�ϲ�������־����
                EnableLog = false;
            }
        }

        [Serializable]
        public class _Skin {
            public bool UsePlusButtonImage        { get; set; }
            public string PlusButtonImageFile     { get; set; }
            public bool UseCloseButtonImage       { get; set; }
            public string CloseButtonImageFile    { get; set; }
            public int CloseButtonImageOffsetX    { get; set; }
            public int CloseButtonImageOffsetY    { get; set; }
            public bool UseLockIconImage          { get; set; }
            public string LockIconImageFile       { get; set; }
            public int LockIconImageOffsetX       { get; set; }
            public int LockIconImageOffsetY       { get; set; }
            public bool UseFolderMenuIcon            { get; set; }
            public string FolderMenuIconFile      { get; set; }
            public bool UseBackIcon                  { get; set; }
            public string BackIconFile            { get; set; }
            public bool UseForwardIcon               { get; set; }
            public string ForwardIconFile         { get; set; }
            public bool UseNewTabIcon                { get; set; }
            public string NewTabIconFile          { get; set; }
            public bool UseNewWindowIcon             { get; set; }
            public string NewWindowIconFile       { get; set; }
            public AreaBackground TabBackground  { get; set; }  // for tabs without a color of their own
            public Color TabActiveColor          { get; set; }  // the color in TabBackground is for inactive tabs
            public Color TabHotColor             { get; set; }
            public int ActiveTabBrightness       { get; set; }  // for the image, in percent
            public string TabActiveImageFile     { get; set; }  // instead of the one in TabBackground
            public string TabHotImageFile        { get; set; }
            // from older versions: a picture that has the active, inactive and hovered tab below each other.
            public string TabImagePartsFile      { get; set; }
            public Padding TabContentMargin      { get; set; }
            public int OverlapPixels             { get; set; }
            public int TabHeight                 { get; set; }  // of the tabs that aren't active
            public int ActiveTabExtraHeight      { get; set; }
            public int TabMinWidth               { get; set; }
            public int TabMaxWidth               { get; set; }
            public bool FixedWidthTabs           { get; set; }
            public Font TabTextFont              { get; set; }
            // the ones with AutoColor follow light and dark mode, and don't use the colors that were picked.
            public bool ToolBarTextAutoColor     { get; set; }
            public Color ToolBarTextColor        { get; set; }
            public Color ToolBarTextHotColor     { get; set; }
            public bool ToolBarTextShadow        { get; set; }
            public bool ToolBarShadowAutoColor   { get; set; }
            public Color ToolBarTextShadowColor  { get; set; }
            public Color ToolBarTextShadowHotColor { get; set; }
            public Font ToolBarTextFont          { get; set; }
            public bool TabTextAutoColor         { get; set; }
            public Color TabTextActiveColor      { get; set; }
            public Color TabTextInactiveColor    { get; set; }
            public Color TabTextHotColor         { get; set; }
            public bool TabShadowAutoColor       { get; set; }
            public Color TabShadActiveColor      { get; set; }
            public Color TabShadInactiveColor    { get; set; }
            public Color TabShadHotColor         { get; set; }
            public bool TabTitleShadows          { get; set; }
            public bool TabTextCentered          { get; set; }
            public bool AlignIconWithText        { get; set; }  // when it's centered
            public bool IconAndTextAsUnit        { get; set; }  // otherwise only the text is in the middle
            public AreaBackground TabBarBackground    { get; set; }
            public AreaBackground ButtonBarBackground { get; set; }
            public AreaBackground ButtonBackground    { get; set; }  // for every button on the button bar
            public Color ButtonHotColor          { get; set; }
            public string ButtonHotImageFile     { get; set; }
            public int TabStyle                  { get; set; }  // see TabStyles
            public TabLine TabOutline            { get; set; }
            public int OutlineStyle              { get; set; }  // see TabStyles
            public TabLine TabUnderline          { get; set; }
            public bool RoundedTopsFlared        { get; set; }
            public bool UnderlineOnTop           { get; set; }
            public bool UnderlineShort           { get; set; }
            public bool ScaleTabsForHighDpi      { get; set; }
            public int TabColorStyle             { get; set; }  // see TabColors
            public int TabColorBrightness        { get; set; }  // how much stronger the active tab is, in percent
            public int CirclePosition            { get; set; }  // see TabColors
            public int TabColorOutlineStyle      { get; set; }  // see TabStyles
            public int TabColorOutlineThickness  { get; set; }
            public int TabColorUnderlineThickness { get; set; }
            public bool TabColorUnderlineOnTop   { get; set; }
            public bool TabColorUnderlineShort   { get; set; }
            public bool RememberTabColors        { get; set; }  // for the folder. otherwise a color belongs to its tab.
            public List<TabColor> TabColors      { get; set; }
            public int ColorMode                 { get; set; }  // 0: same as windows, 1: light, 2: dark
            public int ButtonLook                { get; set; }  // 0: rounded, 1: boxy
            public bool UseCustomAccentColor     { get; set; }
            public Color CustomAccentColor       { get; set; }
            public bool UseFluentExplorerGlass   { get; set; }
            public int FluentGlassAddressMode    { get; set; }  // 0: tab bar, 1: address bar, 2: custom height, 3: lowest bar
            public int FluentGlassAddressExtraPixels { get; set; }
            public bool FluentGlassApplyCaptionColor { get; set; }
            public bool FluentGlassCaptionAccentColor { get; set; }  // for the active window
            public Color FluentGlassCaptionColor { get; set; }
            public Color FluentGlassInactiveColor { get; set; }
            public bool FluentGlassApplyBorderColor { get; set; }
            public bool FluentGlassBorderAccentColor { get; set; }
            public Color FluentGlassBorderColor  { get; set; }
            public Color FluentGlassBorderInactiveColor { get; set; }
            public bool FluentGlassSuppressQtChildErase { get; set; }
            public bool UseBackgroundPicture     { get; set; }  // behind the files. the native library reads these from the registry.
            public string BackgroundPictureFile  { get; set; }
            public int BackgroundPicturePosition { get; set; }  // 0-3: top left, top right, bottom left, bottom right, 4: center, 5: stretch, 6: fill
            public int BackgroundPictureOpacity  { get; set; }  // in percent
            public bool CycleBackgroundPictures  { get; set; }
            public string BackgroundPictureFolder { get; set; }
            public bool ActiveTabInBold          { get; set; }
            public bool DrawHorizontalExplorerBarBgColor { get; set; }
            public bool DrawVerticalExplorerBarBgColor { get; set; }

            public _Skin() {
                /* UseTabSkin = false;
                 TabImageFile = "";
                 TabSizeMargin = Padding.Empty;
                 TabContentMargin = Padding.Empty;
                 OverlapPixels = 0;
                 HitTestTransparent = false;
                 TabHeight = 24;
                 TabMinWidth = 50;
                 TabMaxWidth = 200;
                 FixedWidthTabs = false;
                 TabTextFont = Control.DefaultFont;
                 TabTextActiveColor = Color.Black;
                 TabTextInactiveColor = Color.Black;
                 TabTextHotColor = Color.Black;
                 TabShadActiveColor = Color.Gray;
                 TabShadInactiveColor = Color.White;
                 TabShadHotColor = Color.White;
                 TabTitleShadows = false;
                 TabActiveTitleShadow = true;
                 TabInactiveTitleShadow = true;
                 TabHotTitleShadow = true;
                 TabTextCentered = false;
                 UseRebarBGColor = false;
                 RebarColor = Color.Gray;
                 UseRebarImage = false;
                 RebarStretchMode = StretchMode.Full;
                 RebarImageFile = "";
                 RebarImageSeperateBars = false;
                 RebarSizeMargin = Padding.Empty;
                 ActiveTabInBold = false;*/

                BackgroundPictureFile = "";
                BackgroundPicturePosition = 3;
                BackgroundPictureOpacity = 100;
                BackgroundPictureFolder = "";

                /* qwop's default value. */
                UsePlusButtonImage = false;
                PlusButtonImageFile = "";
                UseCloseButtonImage = false;
                CloseButtonImageFile = "";
                CloseButtonImageOffsetX = 0;
                CloseButtonImageOffsetY = 0;
                UseLockIconImage = false;
                LockIconImageFile = "";
                LockIconImageOffsetX = 0;
                LockIconImageOffsetY = 0;
                TabBackground = new AreaBackground();
                TabActiveImageFile = "";
                TabHotImageFile = "";
                TabImagePartsFile = "";
                TabOutline = new TabLine(true, 1, 40, 65);
                OutlineStyle = TabStyles.TopLeftCorner;
                TabUnderline = new TabLine(false, 3, 0, 0);
                TabActiveColor = QTTabBarLib.TabColors.ForActive(TabBackground.Color);
                TabHotColor = QTTabBarLib.TabColors.ForHovered(TabBackground.Color);
                ActiveTabBrightness = 30;
                RoundedTopsFlared = true;
                FolderMenuIconFile = "";
                BackIconFile = "";
                ForwardIconFile = "";
                NewTabIconFile = "";
                NewWindowIconFile = "";
                TabContentMargin = Padding.Empty; // ���ݱ�Ե
                OverlapPixels = 0;  // 
                ActiveTabExtraHeight = 2;
                TabHeight = 28;  // �߶�
                TabMinWidth = 100;  // ��С����
                TabMaxWidth = 200;  // ������
                FixedWidthTabs = false;
                TabTextFont = new Font(Control.DefaultFont.FontFamily, 9f);
                TabTitleShadows = false;  // ��ǩ�ı���Ӱ�Ƿ�����
                TabTextCentered = false; // ��ǩ�ı��Ƿ����
                AlignIconWithText = IconAndTextAsUnit = true;
                ScaleTabsForHighDpi = true;
                TabBarBackground = new AreaBackground();
                ButtonBarBackground = new AreaBackground();
                ButtonBackground = new AreaBackground();
                ButtonHotColor = QTTabBarLib.TabColors.ForHovered(ButtonBackground.Color);
                ButtonHotImageFile = "";
                TabColors = QTTabBarLib.TabColors.MakeDefault();
                RememberTabColors = true;
                TabColorStyle = QTTabBarLib.TabColors.StyleFadeUp;
                TabColorBrightness = 75;
                TabColorOutlineStyle = TabStyles.AllCorners;
                TabColorOutlineThickness = 2;
                TabColorUnderlineThickness = 3;
                ButtonLook = QTUtility.IsWin11 ? 0 : 1;
                ToolBarTextFont = SystemFonts.MenuFont;
                UseFluentExplorerGlass = false;
                CustomAccentColor = AccentColor.Fallback;
                FluentGlassAddressMode = 3;
                FluentGlassAddressExtraPixels = 40;
                FluentGlassApplyCaptionColor = FluentGlassApplyBorderColor = false;
                FluentGlassCaptionAccentColor = FluentGlassBorderAccentColor = true;
                FluentGlassCaptionColor = FluentGlassBorderColor = AccentColor.Fallback;
                FluentGlassInactiveColor = FluentGlassBorderInactiveColor = Color.FromArgb(255, 32, 32, 32);
                FluentGlassSuppressQtChildErase = true;
                ActiveTabInBold = true;
                // for when they stop following light and dark mode.
                bool dark = QTUtility.IsNightMode(ColorMode);
                Color text = TextColor(dark), shadow = ShadowColor(dark);
                ToolBarTextAutoColor = ToolBarShadowAutoColor = TabTextAutoColor = TabShadowAutoColor = true;
                ToolBarTextColor = ToolBarTextHotColor = TabTextActiveColor = TabTextInactiveColor = TabTextHotColor = text;
                ToolBarTextShadowColor = ToolBarTextShadowHotColor = TabShadActiveColor = TabShadInactiveColor = TabShadHotColor = shadow;
                DrawHorizontalExplorerBarBgColor = false; // 
                DrawVerticalExplorerBarBgColor = false; // 
            }

            internal static Color TextColor(bool dark) {
                return dark ? Color.White : Color.Black;
            }

            internal static Color ShadowColor(bool dark) {
                return dark ? Color.Black : Color.White;
            }

            internal Color TabTextColor(bool selected, bool hot) {
                if(TabTextAutoColor) return TextColor(QTUtility.InNightMode);
                return selected ? TabTextActiveColor : hot ? TabTextHotColor : TabTextInactiveColor;
            }

            internal Color TabShadowColor(bool selected, bool hot) {
                if(!TabTitleShadows) return Color.Empty;
                if(TabShadowAutoColor) return ShadowColor(QTUtility.InNightMode);
                return selected ? TabShadActiveColor : hot ? TabShadHotColor : TabShadInactiveColor;
            }

            internal Color ButtonTextColor(bool hot) {
                if(ToolBarTextAutoColor) return TextColor(QTUtility.InNightMode);
                return hot ? ToolBarTextHotColor : ToolBarTextColor;
            }

            internal Color ButtonShadowColor(bool hot) {
                if(!ToolBarTextShadow) return Color.Empty;
                if(ToolBarShadowAutoColor) return ShadowColor(QTUtility.InNightMode);
                return hot ? ToolBarTextShadowHotColor : ToolBarTextShadowColor;
            }
        }

        [Serializable]
        public class _BBar {
            public int[] ButtonIndexes           { get; set; }
            public string[] ActivePluginIDs      { get; set; }
            public bool LargeButtons             { get; set; }
            public bool LockSearchBarWidth       { get; set; }
            public bool LockDropDownButtons      { get; set; }
            public bool ShowButtonLabels         { get; set; }
            public string ImageStripPath         { get; set; }
            public bool EverythingSearch         { get; set; }
            public int EverythingResults         { get; set; }
            
            public _BBar() {
                /* // the old 
                ButtonIndexes = QTUtility.IsXP 
                        ? new int[] {1, 2, 0, 3, 4, 5, 0, 6, 7, 0, 11, 13, 12, 14, 15, 0, 9, 20} 
                        : new int[] {3, 4, 5, 0, 6, 7, 0, 11, 13, 12, 14, 15, 0, 9, 20};
                ActivePluginIDs = new string[0];
                LockDropDownButtons = false;
                LargeButtons = true;
                LockSearchBarWidth = false;
                ShowButtonLabels = false;
                ImageStripPath = ""; */

                EverythingResults = 100;
                ActivePluginIDs = DefaultButtonBar.PluginIds;
                ButtonIndexes = DefaultButtonBar.GetButtons(ActivePluginIDs.Length > 0);
                LargeButtons = false;
                LockSearchBarWidth	=	true;  // �����������С
                LockDropDownButtons	=	true;  // ����������ť�˵�˳��
                ShowButtonLabels	=	true; // �Ƿ���ʾ��ť��ǩ
                ImageStripPath	=	"";  // �Զ���ͼƬ·��
            }
        }

        [Serializable]
        public class _Mouse {
            public bool MouseScrollsHotWnd       { get; set; }
            public Dictionary<MouseChord, BindAction> GlobalMouseActions { get; set; }
            public Dictionary<MouseChord, BindAction> TabActions { get; set; }
            public Dictionary<MouseChord, BindAction> BarActions { get; set; }
            public Dictionary<MouseChord, BindAction> LinkActions { get; set; }
            public Dictionary<MouseChord, BindAction> BreadcrumbActions { get; set; }
            public Dictionary<MouseChord, BindAction> ItemActions { get; set; }
            public Dictionary<MouseChord, BindAction> MarginActions { get; set; }

            public _Mouse() {
                /*MouseScrollsHotWnd = false;
                GlobalMouseActions = new Dictionary<MouseChord, BindAction> {
                    {MouseChord.X1, BindAction.GoBack},
                    {MouseChord.X2, BindAction.GoForward},
                    {MouseChord.X1 | MouseChord.Ctrl, BindAction.GoFirst},
                    {MouseChord.X2 | MouseChord.Ctrl, BindAction.GoLast}
                };
                TabActions = new Dictionary<MouseChord, BindAction> { 
                    {MouseChord.Middle, BindAction.CloseTab},
                    {MouseChord.Ctrl | MouseChord.Left, BindAction.LockTab},
                    {MouseChord.Double, BindAction.UpOneLevelTab},
                };
                BarActions = new Dictionary<MouseChord, BindAction> {
                    {MouseChord.Double, BindAction.NewTab},
                    {MouseChord.Middle, BindAction.RestoreLastClosed}
                };
                LinkActions = new Dictionary<MouseChord, BindAction> {
                    {MouseChord.Middle, BindAction.ItemOpenInNewTab},
                    {MouseChord.Ctrl | MouseChord.Middle, BindAction.ItemOpenInNewWindow}
                };
                ItemActions = new Dictionary<MouseChord, BindAction> {
                    {MouseChord.Middle, BindAction.ItemOpenInNewTab},
                    {MouseChord.Ctrl | MouseChord.Middle, BindAction.ItemOpenInNewWindow}                        
                };
                MarginActions = new Dictionary<MouseChord, BindAction> {
                    {MouseChord.Double, BindAction.UpOneLevel}
                };*/

                /* qwop's default value. */
                MouseScrollsHotWnd = false;
                // ȫ����궯��
                GlobalMouseActions = new Dictionary<MouseChord, BindAction> {
                    {MouseChord.X1, BindAction.GoBack},
                    {MouseChord.X2, BindAction.GoForward},
                    {MouseChord.X1 | MouseChord.Ctrl, BindAction.GoFirst},
                    {MouseChord.X2 | MouseChord.Ctrl, BindAction.GoLast}
                };
               // ��ǩ����
                TabActions = new Dictionary<MouseChord, BindAction> { 
                    {MouseChord.Middle, BindAction.CloseTab},
                    {MouseChord.Ctrl | MouseChord.Left, BindAction.LockTab},
                    {MouseChord.Double, BindAction.UpOneLevelTab},
                };
                // ��ǩBar������
               BarActions = new Dictionary<MouseChord, BindAction> {
                    {MouseChord.Double, BindAction.NewTab},
                    {MouseChord.Middle, BindAction.RestoreLastClosed},
                    {MouseChord.Ctrl | MouseChord.Middle, BindAction.TearOffCurrent}
                };
                // �ļ������Ӷ���
                LinkActions = new Dictionary<MouseChord, BindAction> {
                    {MouseChord.Middle, BindAction.ItemOpenInNewTab},
                    {MouseChord.Ctrl | MouseChord.Middle, BindAction.ItemOpenInNewWindow}
                };
                BreadcrumbActions = new Dictionary<MouseChord, BindAction> {
                    {MouseChord.Middle, BindAction.ItemOpenInNewTab}
                };
                // ��Դ��������Ŀ�հ״�
               ItemActions = new Dictionary<MouseChord, BindAction> {
                    {MouseChord.Middle, BindAction.ItemOpenInNewTab},
                    {MouseChord.Ctrl | MouseChord.Middle, BindAction.ItemOpenInNewTabNoSel}                        
                };

               // ��Դ�������հ״�
               MarginActions = new Dictionary<MouseChord, BindAction> {
                    { MouseChord.Double, BindAction.UpOneLevel}
                    // add by qwop //
                    ,{ MouseChord.Middle, BindAction.BrowseFolder}
                    // ctrl + ˫�� ��������ʾ��
                    ,{ ( MouseChord) 66, BindAction.OpenCmd } // ===  {MouseChord.Ctrl | MouseChord.Double, BindAction.OpenCmd}
                    ,{ MouseChord.Ctrl | MouseChord.Middle, BindAction.ItemsOpenInNewTabNoSel}
                    // add by qwop //
                };
            }
        }

        [Serializable]
        public class _Keys {
            public int[] Shortcuts               { get; set; }
            public Dictionary<string, int[]> PluginShortcuts { get; set; } 
            public bool UseTabSwitcher           { get; set; }

            public _Keys() {
                // ��ʼ��Ĭ�ϵĿ�ݼ��ֵ���
                var dict = new Dictionary<BindAction, Keys> {
                    // ���˲���
                    {BindAction.GoBack,             Key.Left  | Key.Alt},
                    // ǰ������
                    {BindAction.GoForward,          Key.Right | Key.Alt},
                    // ��ת��һ��
                    {BindAction.GoFirst,            Key.Left  | Key.Control | Key.Alt},
                    // ��ת���һ��
                    {BindAction.GoLast,             Key.Right | Key.Control | Key.Alt},
                    // ��һ����ǩ
                    {BindAction.NextTab,            Key.Tab   | Key.Control},
                    // ��һ����ǩ
                    {BindAction.PreviousTab,        Key.Tab   | Key.Control | Key.Shift},
                    //  �½���ǩ
                    {BindAction.NewTab,             Key.T     | Key.Control},
                    // �´���
                    {BindAction.NewWindow,          Key.T     | Key.Control | Key.Shift},
                    // �رձ�ǩ
                    {BindAction.CloseCurrent,       Key.W     | Key.Control},
                    // �ر�������ǩ
                    {BindAction.CloseAllButCurrent, Key.W     | Key.Control | Key.Shift},
                    // �ָ��رյı�ǩ
                    {BindAction.RestoreLastClosed,  Key.Z     | Key.Control | Key.Shift},
                    // ȡ���������̿�ݼ�
                   // {BindAction.LockCurrent,        Key.L     | Key.Control},
                   // {BindAction.LockAll,            Key.L     | Key.Control | Key.Shift},
                    {BindAction.BrowseFolder,       Key.O     | Key.Control},
                    // ��ѡ��
                    {BindAction.ShowOptions,        Key.O     | Key.Alt},
                    // ��ʾ�������˵�
                    {BindAction.ShowToolbarMenu,    Key.Oemcomma  | Key.Alt},
                    // ��ʾ��ǩ�˵�
                    {BindAction.ShowTabMenuCurrent, Key.OemPeriod | Key.Alt},
                    // ��ʾ��ǩ��˵�
                    {BindAction.ShowGroupMenu,      Key.G     | Key.Alt},
                    // ��ʾ�û�Ӧ�ó���˵�
                    {BindAction.ShowUserAppsMenu,   Key.H     | Key.Alt},
                    // ��ʾ�����ǩ�˵�
                    {BindAction.ShowRecentTabsMenu, Key.U     | Key.Alt},
                    // ��ʾ����ļ��˵�
                    {BindAction.ShowRecentFilesMenu,Key.F     | Key.Alt},
                    // Bug fix �ȼ���ͻ�� ���� by indiff
                    // {BindAction.NewFile,            Key.N     | Key.Control},
                    {BindAction.NewFile,            Key.N     | Key.Control | Key.Alt},
                    // {BindAction.NewFolder,          Key.N     | Key.Control | Key.Shift},
                   //  {BindAction.NewFolder,          Key.N     | Key.Shift }, // ϵͳĬ���Դ�
                   // ������ǩ��
                   {BindAction.CreateNewGroup,     Key.D    | Key.Control},
                   // ���ӵ���ǩ��
                 //  {BindAction.AddToGroup,         Key.D    | Key.Control  },
                   // {BindAction.AddToGroup,         Key.G    | Key.Control | Key.Alt },
                };
                // �޸�����Խ������ by indiff
                var keyboardActionCount = (int)BindAction.KEYBOARD_ACTION_COUNT;
                Shortcuts = new int[keyboardActionCount];
                // �����ݼ�
                PluginShortcuts = new Dictionary<string, int[]>();
                foreach(var pair in dict)
                {
                    var pairKey = (int)pair.Key;
                    // �޸�����Խ������ by indiff
                    if (pairKey > keyboardActionCount - 1)
                    {
                        continue;
                    }
                    Shortcuts[pairKey] = (int)pair.Value | QTUtility.FLAG_KEYENABLED;
                }
                // ���ñ�ǩ�л���
                UseTabSwitcher = true;
            }
        }

        [Serializable]
        public class _Plugin {
            public string[] Enabled              { get; set; }
            // set by a build from before tab manager got its name.
            public bool ExtraPluginsAdded        { get; set; }
            public bool TabManagerAdded          { get; set; }

            public _Plugin() {
                // the default button bar has buttons of these.
                Enabled = DefaultButtonBar.PluginIds;
            }
        }

        [Serializable]
        public class _Lang {
            public string[] PluginLangFiles      { get; set; }
            public bool UseLangFile              { get; set; }
            public string LangFile { get; set; }
            public string BuiltInLang { get; set; }
            public int BuiltInLangSelectedIndex { get; set; }
            public _Lang() {
                UseLangFile = false;
                LangFile = "";
                PluginLangFiles = new string[0];
                // WorkingConfig.lang.BuiltInLangSelectedIndex;
                // modify by qwop  at http://q.cnblogs.com/q/14857/  // en-US
                var uiCulture = System.Globalization.CultureInfo.InstalledUICulture.Name;
                var lUiCulture = uiCulture.ToLower();
                if (uiCulture.Equals("zh-CN") || lUiCulture.Equals("zh") || lUiCulture.Equals("cn"))
                {
                    BuiltInLangSelectedIndex = 1;
                    BuiltInLang = "��������";
                }
                else if (uiCulture.Equals("de_DE") || lUiCulture.Equals("de"))
                {
                    BuiltInLangSelectedIndex = 2;
                    BuiltInLang = "German";
                }
                else if (uiCulture.Equals("pt_BR") || lUiCulture.Equals("br") ||  lUiCulture.Equals("pt"))
                {
                    BuiltInLangSelectedIndex = 3;
                    BuiltInLang = "Brazil";
                }
                else if (uiCulture.Equals("es_ES") || lUiCulture.Equals("es") )
                {
                    BuiltInLangSelectedIndex = 4;
                    BuiltInLang = "Spanish";
                }
                else if (uiCulture.Equals("fr_FR") || lUiCulture.Equals("fr"))
                {
                    BuiltInLangSelectedIndex = 5;
                    BuiltInLang = "French";
                }
                else if (uiCulture.Equals("tr_TR") || lUiCulture.Equals("tr"))
                {
                    BuiltInLangSelectedIndex = 6;
                    BuiltInLang = "Turkish";
                }
                else if (uiCulture.Equals("ru_RU") || lUiCulture.Equals("ru"))
                {  // Сд�ж϶���˹
                    BuiltInLangSelectedIndex = 7;
                    BuiltInLang = "Russian";
                }
                else {
                    BuiltInLangSelectedIndex = 0;
                    BuiltInLang = "English";
                }
              //  BuiltInLangSelectedIndex = 0;// English version
            }
        }

        [Serializable]
        public class _Desktop {
            public int FirstItem                 { get; set; }
            public int SecondItem                { get; set; }
            public int ThirdItem                 { get; set; }
            public int FourthItem                { get; set; }
            public bool GroupExpanded            { get; set; }
            public bool RecentTabExpanded        { get; set; }
            public bool ApplicationExpanded      { get; set; }
            public bool RecentFileExpanded       { get; set; }
            public bool TaskBarDblClickEnabled   { get; set; }
            public bool DesktopDblClickEnabled   { get; set; }
            public bool LockMenu                 { get; set; }
            public bool TitleBackground          { get; set; }
            public bool IncludeGroup             { get; set; }
            public bool IncludeRecentTab         { get; set; }
            public bool IncludeApplication       { get; set; }
            public bool IncludeRecentFile        { get; set; }
            public bool OneClickMenu             { get; set; }
            public bool EnableAppShortcuts       { get; set; }
            public int Width                     { get; set; }
            public int lstSelectedIndex          { get; set; } /*���ѡ�еĲ˵���.*/
            public _Desktop() {
                FirstItem = 0;
                SecondItem = 1;
                ThirdItem = 2;
                FourthItem = 3;
                GroupExpanded = false;
                RecentTabExpanded = false;
                ApplicationExpanded = false;
                RecentFileExpanded = false;
                TaskBarDblClickEnabled = true;
                DesktopDblClickEnabled = true;
                LockMenu = false;
                TitleBackground = false;
                IncludeApplication = true;
                IncludeRecentTab = true;
                IncludeApplication = true;
                IncludeRecentFile = true;
                OneClickMenu = false;
                EnableAppShortcuts = true;
                Width = 80;

                // qwop's default value.
                Width = 12;

                // ���ѡ�еĲ˵�������Ĭ��Ϊ0. �´δ򿪵�ʱ���Զ���λ��������
                lstSelectedIndex = 4; // general
            }
        }
    }

    public static class ConfigManager {
        public static Config LoadedConfig;

        public static void Initialize() {
            LoadedConfig = new Config();
            QTUtility2.log("��ʼ��������Ϣ�ɹ�");
            ReadConfig();
            QTUtility.InNightMode = QTUtility.getNightMode();
            QTUtility2.log("ע�����ȡ������Ϣ�ɹ�");
        }

        public static void UpdateConfig(bool fBroadcast = true) {
            QTUtility.InNightMode = QTUtility.getNightMode();
            ShellColors.Refresh();
            QTUtility.TextResourcesDic = Config.Lang.UseLangFile && File.Exists(Config.Lang.LangFile)
                    ? QTUtility.ReadLanguageFile(Config.Lang.LangFile)
                    : null;
            QTUtility.ValidateTextResources();
            StaticReg.ClosedTabHistoryList.MaxCapacity = Config.Misc.TabHistoryCount;
            StaticReg.ExecutedPathsList.MaxCapacity = Config.Misc.FileHistoryCount;
            DropDownMenuBase.InitializeMenuRenderer();
            ContextMenuStripEx.InitializeMenuRenderer();
            // Options run on their own STA thread. Reloading managed plugins here can
            // dispose Explorer-owned objects while their UI thread is still using
            // them. Persist the selection now and load it on the next Explorer start.
            QTUtility2.log("Plugin refresh deferred until Explorer restart");
            InstanceManager.LocalTabBroadcast(tabbar => tabbar.RefreshOptions());
            if(fBroadcast) {
                // SyncTaskBarMenu(); todo
                InstanceManager.StaticBroadcast(() => {
                    ReadConfig();
                    UpdateConfig(false);
                });
            }
        }

        // after the saved settings were replaced as a whole.
        public static void UseSavedSettings(int page) {
            LoadedConfig = new Config();
            ReadConfig();
            LoadedConfig.desktop.lstSelectedIndex = page;
            // saved again, so other programs with qttabbar in them don't have to convert old settings.
            WriteConfig();
            GroupsManager.LoadGroups();
            GroupsManager.SaveGroups();
            AppsManager.LoadApps();
            AppsManager.SaveApps();
            UpdateConfig();
        }

        // turns a value of the registry into the type of its setting.
        private static object FromSaved(Type t, object value) {
            if(t == typeof(bool)) return (int)value != 0;
            if(t.IsEnum) return Enum.Parse(t, value.ToString());
            if(t == typeof(int) || t == typeof(string)) return value;
            using(MemoryStream stream = new MemoryStream(Encoding.UTF8.GetBytes(value.ToString()))) {
                if(t == typeof(Font)) {
                    XmlSerializableFont font = new DataContractJsonSerializer(typeof(XmlSerializableFont)).ReadObject(stream) as XmlSerializableFont;
                    return font == null ? null : font.ToFont();
                }
                return new DataContractJsonSerializer(t).ReadObject(stream);
            }
        }

        // brings over what older versions saved in another way.
        private static void ReadOldSkin(Config._Skin skin, Func<string, object> read) {
            Func<string, Type, object, object> old = (name, type, missing) => {
                object value = read(name);
                return value == null ? missing : FromSaved(type, value);
            };
            if(read("UseRebarBGColor") != null) {
                Func<AreaBackground> make = () => AreaBackground.FromOldSettings(
                        (bool)old("UseRebarBGColor", typeof(bool), true),
                        (Color)old("RebarColor", typeof(Color), Color.Empty),
                        (int)old("RebarColorStyle", typeof(int), 0),
                        (bool)old("UseRebarImage", typeof(bool), false),
                        (string)old("RebarImageFile", typeof(string), ""),
                        (StretchMode)old("RebarStretchMode", typeof(StretchMode), StretchMode.Tile),
                        (Padding)old("RebarSizeMargin", typeof(Padding), Padding.Empty),
                        skin.UseFluentExplorerGlass);
                if(read("TabBarBackground") == null) skin.TabBarBackground = make();
                if(read("ButtonBarBackground") == null) skin.ButtonBarBackground = make();
            }
            if(read("TabBackground") == null && (read("UseTabSkin") != null || read("UseAllTabsColor") != null)) {
                skin.TabBackground = AreaBackground.FromOldTabSettings(
                        (bool)old("UseAllTabsColor", typeof(bool), false),
                        (Color)old("AllTabsColor", typeof(Color), Color.Empty),
                        (int)old("AllTabsColorStyle", typeof(int), TabColors.StyleFadeUp),
                        (bool)old("UseTabSkin", typeof(bool), false),
                        (string)old("TabImageFile", typeof(string), ""),
                        (Padding)old("TabSizeMargin", typeof(Padding), Padding.Empty));
                skin.TabImagePartsFile = skin.TabBackground.PictureFile;
            }
            if(read("OutlineStyle") == null) ReadOldTabLook(skin, read, old);
            if(read("TabActiveColor") == null && skin.TabBackground != null) {
                // the active tab had the same color, only stronger.
                skin.TabActiveColor = TabColors.Strengthen(skin.TabBackground.Color, (int)old("ActiveTabColorStrength", typeof(int), 75));
                skin.TabHotColor = TabColors.ForHovered(skin.TabBackground.Color);
            }
            // the title bar and the border had one together.
            if(read("FluentGlassBorderInactiveColor") == null) skin.FluentGlassBorderInactiveColor = skin.FluentGlassInactiveColor;
            if(read("ToolBarTextColor") != null && read("ToolBarTextHotColor") == null) {
                skin.ToolBarTextHotColor = skin.ToolBarTextColor;
            }
            if(read("TabTextAutoColor") == null) {
                // one setting was for all of them. colors that nobody changed can follow light and dark mode now.
                bool dark = QTUtility.IsNightMode(skin.ColorMode), auto = !(bool)old("SkinAutoColorChangeClose", typeof(bool), false);
                Func<Color, Color[], bool> follows = (color, saved) => auto || saved.All(one => one.ToArgb() == color.ToArgb());
                if(read("ToolBarTextShadowColor") != null) skin.ToolBarTextShadowHotColor = skin.ToolBarTextShadowColor;
                Color text = Config._Skin.TextColor(dark), shadow = Config._Skin.ShadowColor(dark);
                skin.ToolBarTextAutoColor = follows(text, new[] { skin.ToolBarTextColor, skin.ToolBarTextHotColor });
                skin.ToolBarShadowAutoColor = follows(shadow, new[] { skin.ToolBarTextShadowColor });
                skin.TabTextAutoColor = follows(text, new[] { skin.TabTextActiveColor, skin.TabTextInactiveColor, skin.TabTextHotColor });
                bool active = (bool)old("TabActiveTitleShadow", typeof(bool), true), inactive = (bool)old("TabInactiveTitleShadow", typeof(bool), true),
                        hot = (bool)old("TabHotTitleShadow", typeof(bool), true);
                skin.TabShadowAutoColor = active && inactive && hot && follows(shadow, new[] { skin.TabShadActiveColor, skin.TabShadInactiveColor, skin.TabShadHotColor });
                // the shadow could be switched off for a state.
                if(!active) skin.TabShadActiveColor = Color.FromArgb(0, skin.TabShadActiveColor);
                if(!inactive) skin.TabShadInactiveColor = Color.FromArgb(0, skin.TabShadInactiveColor);
                if(!hot) skin.TabShadHotColor = Color.FromArgb(0, skin.TabShadHotColor);
            }
            foreach(TabColor color in (skin.TabColors ?? new List<TabColor>()).Where(color => color != null && !color.HasOpacity)) {
                color.Color = TabColors.WithOldOpacity(color.Color, skin.TabColorStyle);
                color.HasOpacity = true;
            }
        }

        // from before the outline had styles: the edge at the top and left was a line of its own.
        private static void ReadOldTabLook(Config._Skin skin, Func<string, object> read, Func<string, Type, object, object> old) {
            TabLine edge = (TabLine)old("TabEdge", typeof(TabLine), null), outline = read("TabOutline") == null ? new TabLine(false, 1, 40, 65) : skin.TabOutline;
            if(edge == null) {
                edge = new TabLine(true, 1, 40, 65);
                if(read("BoxesHighlight") != null) edge.On = (bool)old("BoxesHighlight", typeof(bool), true);
                else if(read("OriginalTabLook") != null) edge.On = !(bool)old("OriginalTabLook", typeof(bool), false);
                outline.On = skin.TabStyle == TabStyles.Pills && (bool)old("PillsOutline", typeof(bool), false);
                // the underline was a style of its own.
                if(skin.TabStyle == 3) {
                    skin.TabStyle = TabStyles.Boxes;
                    edge.On = false;
                    skin.TabUnderline.On = true;
                }
            }
            bool wasPills = skin.TabStyle == TabStyles.Pills;
            if(wasPills) {
                edge.On = false;
                if(!(bool)old("PillsRound", typeof(bool), true)) skin.TabStyle = TabStyles.RoundedBoxes;
            }
            skin.OutlineStyle = outline.On ? TabStyles.AllCorners : TabStyles.TopLeftCorner;
            skin.TabOutline = edge.On && !outline.On ? edge : outline;
            skin.TabOutline.ReadOldColor(40, 65);
            skin.TabUnderline.ReadOldColor(0, 0);
            if(read("TabHeight") == null && read("TabStyle") == null) return;
            // in boxes, and with a picture in three parts, the active tab was taller than the others.
            bool taller = skin.TabStyle == TabStyles.Boxes ||
                    skin.TabBackground != null && skin.TabBackground.UsePicture && !string.IsNullOrEmpty(skin.TabImagePartsFile) && skin.TabImagePartsFile == skin.TabBackground.PictureFile;
            skin.ActiveTabExtraHeight = taller ? 2 : 0;
            skin.TabHeight = (read("TabHeight") == null ? 30 : skin.TabHeight) - skin.ActiveTabExtraHeight;
        }

        // the look from the values of an exported file.
        public static Config._Skin MakeSkin(IDictionary<string, object> values) {
            Config._Skin skin = new Config._Skin();
            Func<string, object> read = name => {
                object value;
                return values.TryGetValue(name, out value) ? value : null;
            };
            foreach(PropertyInfo property in typeof(Config._Skin).GetProperties()) {
                object value = read(property.Name);
                if(value != null) property.SetValue(skin, FromSaved(property.PropertyType, value), null);
            }
            ReadOldSkin(skin, read);
            CheckSkin(skin);
            return skin;
        }

        private static void CheckSkin(Config._Skin skin) {
            skin.TabHeight = QTUtility.ValidateMinMax(skin.TabHeight, 10, 50);
            // ������ǩ��С����
				skin.TabMinWidth = QTUtility.ValidateMinMax(skin.TabMinWidth, 10, 999);
            skin.TabMaxWidth = QTUtility.ValidateMinMax(skin.TabMaxWidth, 50, 999);
            skin.OverlapPixels = QTUtility.ValidateMinMax(skin.OverlapPixels, 0, 20);
            skin.TabTextFont = skin.TabTextFont ?? Control.DefaultFont;
            skin.ColorMode = QTUtility.ValidateMinMax(skin.ColorMode, 0, 2);
            skin.ActiveTabExtraHeight = QTUtility.ValidateMinMax(skin.ActiveTabExtraHeight, 0, 20);
            if(skin.TabStyle != TabStyles.RoundedTops && skin.TabStyle != TabStyles.Pills && skin.TabStyle != TabStyles.RoundedBoxes) skin.TabStyle = TabStyles.Boxes;
            skin.TabOutline = (skin.TabOutline ?? new TabLine(true, 1, 40, 65)).Checked();
            skin.TabUnderline = (skin.TabUnderline ?? new TabLine(false, 3, 0, 0)).Checked();
            skin.OutlineStyle = QTUtility.ValidateMinMax(skin.OutlineStyle, TabStyles.TopLeftCorner, TabStyles.AllCorners);
            skin.TabColorOutlineStyle = QTUtility.ValidateMinMax(skin.TabColorOutlineStyle, TabStyles.TopLeftCorner, TabStyles.AllCorners);
            skin.TabColorOutlineThickness = QTUtility.ValidateMinMax(skin.TabColorOutlineThickness, 1, TabLine.MaxThickness);
            skin.TabColorUnderlineThickness = QTUtility.ValidateMinMax(skin.TabColorUnderlineThickness, 1, TabLine.MaxThickness);
            skin.TabColorBrightness = QTUtility.ValidateMinMax(skin.TabColorBrightness, 0, 100);
            skin.CirclePosition = QTUtility.ValidateMinMax(skin.CirclePosition, TabColors.CircleLeftOfText, TabColors.CircleRightOfText);
            skin.TabActiveImageFile = skin.TabActiveImageFile ?? "";
            skin.TabHotImageFile = skin.TabHotImageFile ?? "";
            skin.TabImagePartsFile = skin.TabImagePartsFile ?? "";
            skin.TabColorStyle = QTUtility.ValidateMinMax(skin.TabColorStyle, TabColors.StyleFull, TabColors.StyleUnderline);
            skin.TabBackground = (skin.TabBackground ?? new AreaBackground()).Checked();
            skin.ActiveTabBrightness = QTUtility.ValidateMinMax(skin.ActiveTabBrightness, 0, 100);
            skin.TabBarBackground = (skin.TabBarBackground ?? new AreaBackground()).Checked();
            skin.ButtonBarBackground = (skin.ButtonBarBackground ?? new AreaBackground()).Checked();
            skin.ButtonBackground = (skin.ButtonBackground ?? new AreaBackground()).Checked();
            skin.ButtonHotImageFile = skin.ButtonHotImageFile ?? "";
            skin.BackgroundPictureFile = skin.BackgroundPictureFile ?? "";
            skin.BackgroundPictureFolder = skin.BackgroundPictureFolder ?? "";
            skin.BackgroundPicturePosition = QTUtility.ValidateMinMax(skin.BackgroundPicturePosition, 0, 6);
            skin.BackgroundPictureOpacity = QTUtility.ValidateMinMax(skin.BackgroundPictureOpacity, 1, 100);
            skin.ToolBarTextFont = skin.ToolBarTextFont ?? SystemFonts.MenuFont;
            skin.TabColors = skin.TabColors ?? TabColors.MakeDefault();
            skin.TabColors.RemoveAll(color => color == null);
            skin.ButtonLook = QTUtility.ValidateMinMax(skin.ButtonLook, 0, 1);
            skin.FluentGlassAddressMode = QTUtility.ValidateMinMax(skin.FluentGlassAddressMode, 0, 3);
            skin.FluentGlassAddressExtraPixels = QTUtility.ValidateMinMax(skin.FluentGlassAddressExtraPixels, 0, 400);
            if(skin.FluentGlassInactiveColor == Color.Empty) {
                skin.FluentGlassInactiveColor = Color.FromArgb(255, 32, 32, 32);
            }
            if(skin.FluentGlassBorderInactiveColor == Color.Empty) skin.FluentGlassBorderInactiveColor = skin.FluentGlassInactiveColor;
            Func<Padding, Padding> validatePadding = p => {
                p.Left   = QTUtility.ValidateMinMax(p.Left,   0, 99);
                p.Top    = QTUtility.ValidateMinMax(p.Top,    0, 99);
                p.Right  = QTUtility.ValidateMinMax(p.Right,  0, 99);
                p.Bottom = QTUtility.ValidateMinMax(p.Bottom, 0, 99);
                return p;
            };
            skin.TabContentMargin = validatePadding(skin.TabContentMargin);
            skin.FolderMenuIconFile = skin.FolderMenuIconFile ?? "";
            skin.BackIconFile = skin.BackIconFile ?? "";
            skin.ForwardIconFile = skin.ForwardIconFile ?? "";
            skin.NewTabIconFile = skin.NewTabIconFile ?? "";
            skin.NewWindowIconFile = skin.NewWindowIconFile ?? "";
            if(string.IsNullOrEmpty(skin.PlusButtonImageFile) || !File.Exists(skin.PlusButtonImageFile)) {
                skin.PlusButtonImageFile = "";
            }
            if(string.IsNullOrEmpty(skin.CloseButtonImageFile) || !File.Exists(skin.CloseButtonImageFile)) {
                skin.CloseButtonImageFile = "";
            }
            if(string.IsNullOrEmpty(skin.LockIconImageFile) || !File.Exists(skin.LockIconImageFile)) {
                skin.LockIconImageFile = "";
            }
            skin.CloseButtonImageOffsetX = QTUtility.ValidateMinMax(skin.CloseButtonImageOffsetX, -50, 50);
            skin.CloseButtonImageOffsetY = QTUtility.ValidateMinMax(skin.CloseButtonImageOffsetY, -50, 50);
            skin.LockIconImageOffsetX = QTUtility.ValidateMinMax(skin.LockIconImageOffsetX, -50, 50);
            skin.LockIconImageOffsetY = QTUtility.ValidateMinMax(skin.LockIconImageOffsetY, -50, 50);
        }

        public static void ReadConfig() {
            try
            {
                const string RegPath = RegConst.Root + RegConst.Config;

                var categories =
                    from categoryProperty in typeof(Config).GetProperties()
                    where categoryProperty.CanWrite
                    let categoryType = categoryProperty.PropertyType
                    let categoryObject = categoryProperty.GetValue(LoadedConfig, null)
                    select new {
                        keyPath = RegPath + categoryType.Name.Substring(1),
                        categoryObject, 
                        settings = (
                            from settingProperty in categoryType.GetProperties()
                            select new {
                                name = settingProperty.Name,
                                type = settingProperty.PropertyType,
                                value = settingProperty.GetValue(categoryObject, null),
                                property = settingProperty
                            }
                        )
                    };

                foreach(var category in categories) {
                    using (var key=Registry.CurrentUser.CreateSubKey(category.keyPath)) {
                        Config._Skin savedSkin = category.categoryObject as Config._Skin;
                        foreach(var setting in category.settings) {
                                object value = key.GetValue(setting.name);
                                if (value == null) { continue;}

                                setting.property.SetValue(category.categoryObject, FromSaved(setting.type, value), null);
                            
                           
                        }
                        if(savedSkin != null) {
                            ReadOldSkin(savedSkin, key.GetValue);
                            if(key.GetValue("UseBackgroundPicture") == null && OldBackgroundPicture.Read(OldBackgroundPicture.ConfigFile, savedSkin)) {
                                // the native library only knows the saved ones.
                                key.SetValue("BackgroundPictureFile", savedSkin.BackgroundPictureFile);
                                key.SetValue("BackgroundPicturePosition", savedSkin.BackgroundPicturePosition);
                                key.SetValue("BackgroundPictureOpacity", savedSkin.BackgroundPictureOpacity);
                                key.SetValue("CycleBackgroundPictures", savedSkin.CycleBackgroundPictures ? 1 : 0);
                                key.SetValue("BackgroundPictureFolder", savedSkin.BackgroundPictureFolder);
                                key.SetValue("UseBackgroundPicture", savedSkin.UseBackgroundPicture ? 1 : 0);
                            }
                        }
                        Config._Tips savedTips = category.categoryObject as Config._Tips;
                        if(savedTips != null && savedTips.ImageExt != null
                                && key.GetValue("ImageExt") != null && key.GetValue("VideoExt") == null) {
                            // settings saved before videos had their own list have them in the list of images.
                            List<string> videos = ThumbnailTooltipForm.MakeDefaultVideoExts();
                            savedTips.VideoExt = savedTips.ImageExt.Where(videos.Contains).ToList();
                            savedTips.ImageExt = savedTips.ImageExt.Except(videos).ToList();
                        }
                    }
                }

                using(IDLWrapper wrapper = new IDLWrapper(Config.Window.DefaultLocation)) {
                    if(!wrapper.Available) {
                        Config.Window.DefaultLocation = new Config._Window().DefaultLocation;
                    }
                }
                Config.Tips.PreviewFont = Config.Tips.PreviewFont ?? Control.DefaultFont;
                Config.Tips.PreviewMaxWidth = QTUtility.ValidateMinMax(Config.Tips.PreviewMaxWidth, 128, 1920);
                Config.Tips.PreviewMaxHeight = QTUtility.ValidateMinMax(Config.Tips.PreviewMaxHeight, 96, 1200);
                if(Config.Tips.PreviewDelay <= 0) {
                    Config.Tips.PreviewDelay = new Config._Tips().PreviewDelay;
                }
                if(Config.Tips.PreviewOpacity <= 0) {
                    Config.Tips.PreviewOpacity = new Config._Tips().PreviewOpacity;
                }
                if(Config.Tips.PreviewCacheCapacity <= 0) {
                    Config.Tips.PreviewCacheCapacity = new Config._Tips().PreviewCacheCapacity;
                }
                Config.BBar.EverythingResults = QTUtility.ValidateMinMax(Config.BBar.EverythingResults, 1, 1000);
                Config.Tips.PreviewDelay = QTUtility.ValidateMinMax(Config.Tips.PreviewDelay, 50, 5000);
                Config.Tips.PreviewOpacity = QTUtility.ValidateMinMax(Config.Tips.PreviewOpacity, 20, 100);
                Config.Tips.PreviewCacheCapacity = QTUtility.ValidateMinMax(Config.Tips.PreviewCacheCapacity, 8, 1024);
                Config.Misc.TabHistoryCount = QTUtility.ValidateMinMax(Config.Misc.TabHistoryCount, 1, 30);
                Config.Misc.FileHistoryCount = QTUtility.ValidateMinMax(Config.Misc.FileHistoryCount, 1, 30);
                Config.Misc.NetworkTimeout = QTUtility.ValidateMinMax(Config.Misc.NetworkTimeout, 0, 120);
                CheckSkin(Config.Skin);
                Config.DragDrop.TabDropHoverTime = QTUtility.ValidateMinMax(Config.DragDrop.TabDropHoverTime, 100, 5000);
                if(Config.BBar.ButtonIndexes == null) {
                    Config.BBar.ButtonIndexes = new int[0];
                }
                if(Config.BBar.ActivePluginIDs == null) {
                    Config.BBar.ActivePluginIDs = new string[0];
                }
                if(Config.BBar.ImageStripPath == null) {
                    Config.BBar.ImageStripPath = "";
                }
                using(IDLWrapper wrapper = new IDLWrapper(Config.BBar.ImageStripPath)) {
                    // todo: check dimensions
                    if(!wrapper.Available) Config.BBar.ImageStripPath = "";
                }
                List<int> blist = Config.BBar.ButtonIndexes.ToList();
                blist.RemoveAll(i => (i.HiWord() - 1) >= Config.BBar.ActivePluginIDs.Length);
                Config.BBar.ButtonIndexes = blist.ToArray();
                // older defaults had an entry without a mouse button, which nothing could trigger.
                Config.Mouse.LinkActions.Remove(MouseChord.None);
                var keys = Config.Keys.Shortcuts;
                Array.Resize(ref keys, (int)BindAction.KEYBOARD_ACTION_COUNT);
                Config.Keys.Shortcuts = keys;
                foreach(var pair in Config.Keys.PluginShortcuts.Where(p => p.Value == null).ToList()) {
                    Config.Keys.PluginShortcuts.Remove(pair.Key);
                }
                if(QTUtility.IsXP) Config.Tweaks.AlwaysShowHeaders = false;
                if(!QTUtility.IsWin7) Config.Tweaks.RedirectLibraryFolders = false;
                if(!QTUtility.IsXP) Config.Tweaks.KillExtWhileRenaming = true;
                if(QTUtility.IsXP) Config.Tweaks.BackspaceUpLevel = true;
                if(!QTUtility.IsWin7) Config.Tweaks.ForceSysListView = true;
            } catch (Exception e)
            {
                QTUtility2.MakeErrorLog(e, "ReadConfig foreach category");
            }
        }

        public static void WriteConfig(bool DesktopOnly = false) {
            WriteConfig(category => !DesktopOnly || category == "desktop");
        }

        public static void WriteConfig(Func<string, bool> includeCategory) {
            const string RegPath = RegConst.Root + RegConst.Config;
            QTUtility2.log("WriteConfig " + RegPath);
            //returns details of setting properties from the included categories
            var settings =
                from categoryProperty in typeof(Config).GetProperties()
                where categoryProperty.CanWrite && includeCategory(categoryProperty.Name)
                let categoryType = categoryProperty.PropertyType
                let categoryObject = categoryProperty.GetValue(LoadedConfig,null)
                from settingProperty in categoryType .GetProperties()
                select new {
                    keyPath = RegPath + categoryType.Name.Substring(1),
                    name = settingProperty.Name,
                    type = settingProperty.PropertyType,
                    value = settingProperty.GetValue(categoryObject, null)
                };

            foreach(var setting in settings) {
                using (var key=Registry.CurrentUser.CreateSubKey(setting.keyPath)) {
                    Type t = setting.type;
                    object value = setting.value;

                    if (t==typeof(bool)) {
                        value=(bool)value ? 1 : 0;
                    } else if (t != typeof(int) && t != typeof(string) && !t.IsEnum) {
                        if (t==typeof(Font)) {
                            value = XmlSerializableFont.FromFont((Font)value);
                            t = typeof(XmlSerializableFont);
                        }
                        var ser = new DataContractJsonSerializer(t);
                        using (var stream=new MemoryStream()) {
                            try {
                                ser.WriteObject(stream,value);
                            } catch (Exception e) {
                                QTUtility2.MakeErrorLog(e);
                            }
                            stream.Position = 0;
                            StreamReader streamReader = new StreamReader(stream);
                            value = streamReader.ReadToEnd();

                            QTUtility2.Close(streamReader);
                            QTUtility2.Close(stream);
                           // if (streamReader != null) { streamReader.Close(); }
                           // if (stream != null) { stream.Close(); }
                        }
                    }
                    key.SetValue(setting.name,value);
                }
            }
			
        }
    }
}
