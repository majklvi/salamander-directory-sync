// SPDX-License-Identifier: GPL-2.0-or-later
#pragma once
#include <string>
#include "help_context.h"
#include "resource.h"

namespace dirsync {
// The same table dialog also presents synchronization and recovery details.
inline unsigned InformationHelpContext(int title) {
    switch(title) {
    case IDS_SYNC_CONFIRM:case IDS_SYNC_RESULT:
    case IDS_UI_COPY_CONFIRM:case IDS_UI_COPY_RESULT:
    case IDS_UI_OVERWRITE_CONFIRM:case IDS_UI_OVERWRITE_RESULT:
    case IDS_UI_DELETE_CONFIRM:case IDS_UI_DELETE_RESULT:
        return IDH_DIRSYNC_SYNCHRONIZATION;
    case IDS_UI_SAVE_CONFIRM:case IDS_UI_SAVE_RESULT:
    case IDS_STORED_RUN:case IDS_STORED_SAVED:
        return IDH_DIRSYNC_RECOVERY;
    default:return IDH_DIRSYNC_RESULTS;
    }
}
// Only these authored, local topics can be passed to the help viewer.
inline const wchar_t* HelpPage(unsigned context) {
    switch(context) {
    case IDH_DIRSYNC_INSTALLATION:return L"hh/dirsync/installation.htm";
    case IDH_DIRSYNC_COMPARISON:return L"hh/dirsync/comparison.htm";
    case IDH_DIRSYNC_RESULTS:return L"hh/dirsync/results.htm";
    case IDH_DIRSYNC_SYNCHRONIZATION:return L"hh/dirsync/synchronization.htm";
    case IDH_DIRSYNC_RECOVERY:return L"hh/dirsync/recovery.htm";
    case IDH_DIRSYNC_PROFILES:return L"hh/dirsync/profiles.htm";
    case IDH_DIRSYNC_SETTINGS:return L"hh/dirsync/settings.htm";
    case IDH_DIRSYNC_PROGRESS:return L"hh/dirsync/progress.htm";
    case IDH_DIRSYNC_ERRORS:return L"hh/dirsync/errors.htm";
    case IDH_DIRSYNC_EXPORTS:return L"hh/dirsync/exports.htm";
    case IDH_DIRSYNC_KEYBOARD:return L"hh/dirsync/keyboard.htm";
    case IDH_DIRSYNC_LIMITS:return L"hh/dirsync/limits.htm";
    default:return L"index.htm";
    }
}
inline const wchar_t* HelpLanguage(const std::wstring& resource) {
    return resource==L"czech"?L"czech":L"english";
}
}
