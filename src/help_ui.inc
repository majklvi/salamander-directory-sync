// SPDX-License-Identifier: GPL-2.0-or-later
// The existing SDK searches the host's shared help directory. Keep this
// standalone plugin's help beside its SPL instead, in the Windows CHM viewer.
std::wstring HelpModuleDirectory() {
    for(size_t size=1024;size<=65536;size*=2) {
        std::vector<wchar_t> path(size);
        const DWORD count=GetModuleFileNameW(instance,path.data(),DWORD(path.size()));
        if(!count)return {};
        if(count<path.size()) {
            std::wstring value(path.data(),count);
            const auto slash=value.find_last_of(L"\\/");
            return slash==std::wstring::npos?std::wstring():value.substr(0,slash+1);
        }
    }
    return {};
}
bool ShowHelp(HWND parent,unsigned context=IDH_DIRSYNC_INDEX) {
    const auto directory=HelpModuleDirectory();
    if(!directory.empty()) {
        const std::wstring root=directory+L"help\\"+dirsync::HelpLanguage(Text(IDS_HELP_LANGUAGE))+L"\\";
        const auto archive=root+L"dirsync.chm";
        if(GetFileAttributesW(archive.c_str())!=INVALID_FILE_ATTRIBUTES) {
            // hh.exe lives in the Windows directory, not System32.
            std::vector<wchar_t> windows(512);
            UINT count=GetWindowsDirectoryW(windows.data(),UINT(windows.size()));
            if(count>=windows.size()) {windows.resize(size_t(count)+1);count=GetWindowsDirectoryW(windows.data(),UINT(windows.size()));}
            if(count && count<windows.size()) {
                const auto viewer=std::wstring(windows.data(),count)+L"\\hh.exe";
                const auto target=L"\""+archive+L"::/"+dirsync::HelpPage(context)+L"\"";
                if(INT_PTR(ShellExecuteW(parent,L"open",viewer.c_str(),target.c_str(),root.c_str(),SW_SHOWNORMAL))>32)return true;
            }
        }
        // The same authored pages remain readable when CHM viewing is absent.
        auto page=root+dirsync::HelpPage(context);
        std::replace(page.begin(),page.end(),L'/',L'\\');
        if(GetFileAttributesW(page.c_str())!=INVALID_FILE_ATTRIBUTES &&
           INT_PTR(ShellExecuteW(parent,L"open",page.c_str(),nullptr,root.c_str(),SW_SHOWNORMAL))>32)return true;
    }
    Message(parent,IDS_HELP_UNAVAILABLE);return false;
}
