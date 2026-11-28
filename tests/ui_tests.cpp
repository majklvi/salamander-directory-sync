// SPDX-FileCopyrightText: 2026 Open Salamander Authors
// SPDX-License-Identifier: GPL-2.0-or-later
// Inspect the compiled shipping dialog, without creating or automating a window.
// Explicit font DPI tests do not simulate a monitor or WM_DPICHANGED.
#define NOMINMAX
#include <windows.h>
#include <string>
#include <vector>
#include <set>
#include <iostream>
#include <stdexcept>
#include <cwctype>
#include <cstring>
#include "../src/resource.h"
#include "../src/previewlayout.h"
#include "../src/displayformat.h"
#include "../src/help.h"
namespace
{
int checks = 0;
void Check(bool ok, const char* message) { ++checks; if (!ok) throw std::runtime_error(message); }
struct Reader
{
    const BYTE* at; const BYTE* end;
    template<class T> T Read()
    {
        Check(size_t(end - at) >= sizeof(T), "resource bounds");
        T value; memcpy(&value, at, sizeof(T)); at += sizeof(T); return value;
    }
    void Align() { while (reinterpret_cast<UINT_PTR>(at) % 4) Read<BYTE>(); }
    std::wstring Text()
    {
        WORD c = Read<WORD>(); if (c == 0xffff) { Read<WORD>(); return {}; }
        std::wstring text; while (c) { text += wchar_t(c); c = Read<WORD>(); } return text;
    }
};
struct Control { DWORD style, id; short x, y, width, height; WORD type; std::wstring text, className; };
std::wstring Caption(const std::wstring& text)
{
    std::wstring value;
    for (size_t i = 0; i < text.size(); ++i)
    {
        if (text[i] != L'&') value += text[i];
        else if (i + 1 < text.size() && text[i + 1] == L'&') { value += L'&'; ++i; }
    }
    return value;
}
void Test(int dialog)
{
    HRSRC resource = FindResourceW(nullptr, MAKEINTRESOURCEW(dialog), MAKEINTRESOURCEW(5));
    Check(resource != nullptr, "shipping dialog resource");
    const BYTE* bytes = static_cast<const BYTE*>(LockResource(LoadResource(nullptr, resource)));
    Check(bytes != nullptr, "dialog data");
    Reader r{bytes, bytes + SizeofResource(nullptr, resource)};
    Check(r.Read<WORD>() == 1 && r.Read<WORD>() == 0xffff, "extended dialog");
    r.Read<DWORD>(); r.Read<DWORD>(); DWORD style = r.Read<DWORD>(); WORD count = r.Read<WORD>();
    r.Read<short>(); r.Read<short>(); short width = r.Read<short>(), height = r.Read<short>();
    r.Text(); r.Text(); r.Text(); Check((style & DS_SETFONT) != 0, "dialog font");
    WORD points = r.Read<WORD>(), weight = r.Read<WORD>(); BYTE italic = r.Read<BYTE>(), charset = r.Read<BYTE>();
    std::wstring face = r.Text(); Check(face == L"MS Shell Dlg", "repository dialog font");
    std::vector<Control> controls; std::set<wchar_t> keys;
    for (WORD i = 0; i < count; ++i)
    {
        r.Align(); r.Read<DWORD>(); r.Read<DWORD>(); Control c{}; c.style = r.Read<DWORD>();
        c.x = r.Read<short>(); c.y = r.Read<short>(); c.width = r.Read<short>(); c.height = r.Read<short>(); c.id = r.Read<DWORD>();
        WORD type = r.Read<WORD>();
        if (type == 0xffff) c.type = r.Read<WORD>();
        else while (type) {c.className+=wchar_t(type);type = r.Read<WORD>();}
        c.text = r.Text(); WORD extra = r.Read<WORD>(); for (WORD j = 0; j < extra; ++j) r.Read<BYTE>();
        for (size_t j = 0; j + 1 < c.text.size(); ++j) if (c.text[j] == L'&')
        {
            if (c.text[j + 1] == L'&') { ++j; continue; }
            Check(keys.insert(wchar_t(towlower(c.text[j + 1]))).second, "unique dialog mnemonic");
        }
        if (c.id == IDC_LIST || c.id == IDC_COMPARE || c.id == IDC_STOP || c.id == IDC_STOP_SYNC || c.id == IDC_SYNCHRONIZE || c.id == IDC_SETTINGS ||
            c.id == IDC_RECOVERY_ROOT || c.id == IDC_SAVE_ORIGINALS || c.id == IDC_KEEP_ORIGINALS || c.id == IDC_OVERWRITE || c.id == IDC_DELETE_FILES || c.id == IDCANCEL ||
            c.id == IDC_INFO_TABLE ||
            c.id == IDC_BROWSE_LEFT || c.id == IDC_BROWSE_RIGHT || c.id == IDC_BROWSE_RECOVERY || c.id == IDOK)
            Check((c.style & WS_TABSTOP) != 0, "primary controls reachable by Tab");
        if(dialog==IDD_INFORMATION && c.id==IDOK)
            Check(c.text==L"OK","standard confirmation caption");
        if(c.id==IDC_STATUS) Check(c.className==L"msctls_statusbar32", "real native status bar");
        if(c.id==IDC_INFO_NOTES || c.id==IDC_ERROR_DETAILS)
            Check(c.type==0x82 && (c.style&SS_NOPREFIX) && !(c.style&(WS_TABSTOP|WS_BORDER|WS_VSCROLL)),
                "explanations are plain wrapping static captions without edit chrome or a Tab stop");
        controls.push_back(c);
    }
    if(dialog==IDD_OPERATION_ERROR) {
        auto control=[&](DWORD id)->const Control& {for(const auto& c:controls)if(c.id==id)return c;throw std::runtime_error("missing operation-error control");};
        Check(width==350 && height==104,"host basic file-error width with context and two path rows");
        const bool czech=control(IDC_ERROR_RETRY).text==L"&Opakovat";
        int x=czech?54:61;
        for(int id:{IDC_ERROR_RETRY,IDC_ERROR_SKIP,IDC_ERROR_SKIP_ALL,IDCANCEL}) {
            const auto& button=control(id);
            Check(button.x==x && button.y==80 && button.width==(czech?56:50) && button.height==14,
                "host centered error-button grid, widened only for Czech captions");x+=czech?62:59;
        }
        for(int id:{IDC_ERROR_SOURCE,IDC_ERROR_TARGET}) {
            const auto& path=control(id);
            Check(path.x==34 && path.width==309 && path.type==0x81 && (path.style&ES_READONLY) && (path.style&WS_TABSTOP) && !(path.style&WS_BORDER),
                "host-aligned borderless paths retain complete selectable Unicode values");
        }
    }
    if(dialog==IDD_TRANSFER_PROGRESS) {
        auto control=[&](DWORD id)->const Control& {for(const auto& c:controls)if(c.id==id)return c;throw std::runtime_error("missing transfer control");};
        Check(width==355 && height==110,"host single-stream progress dialog dimensions");
        for(auto id:{IDC_TRANSFER_FILE_BAR,IDC_TRANSFER_TOTAL_BAR}) {
            const auto& bar=control(id);Check(bar.type==0x82 && bar.x==45 && bar.width==297 && bar.height==12 && !(bar.style&WS_BORDER),
                "borderless static attaches the real host progress control");
        }
        Check(control(IDC_TRANSFER_FILE_BAR).y==40 && control(IDC_TRANSFER_TOTAL_BAR).y==55,"host file and total progress grid");
        Check(control(IDC_TRANSFER_SOURCE).x==45 && control(IDC_TRANSFER_SOURCE).y==11 &&
            control(IDC_TRANSFER_TARGET).y==23 && control(IDC_TRANSFER_PHASE).y==69,"host path and status grid");
        Check(control(IDC_TRANSFER_MINIMIZE).x==92 && control(IDC_TRANSFER_PAUSE).x==152 &&
            (style&WS_MINIMIZEBOX),"native minimize and split pause footer grid");
        Check(control(IDCANCEL).x==212 && control(IDCANCEL).y==87 && control(IDCANCEL).width==50,"native compact footer cancellation button");
    }
    if(dialog==IDD_TRANSFER_SPEED) {
        auto control=[&](DWORD id)->const Control& {for(const auto& c:controls)if(c.id==id)return c;throw std::runtime_error("missing speed control");};
        Check(width==234 && height==88,"host speed-limit dialog dimensions");
        Check((control(IDC_TRANSFER_SPEED_UNLIMITED).style&BS_TYPEMASK)==BS_AUTORADIOBUTTON &&
            (control(IDC_TRANSFER_SPEED_ENABLE).style&BS_TYPEMASK)==BS_AUTORADIOBUTTON &&
            (control(IDC_TRANSFER_SPEED_UNLIMITED).style&WS_GROUP),"native no-limit/set-limit radio group");
        Check(control(IDC_TRANSFER_SPEED_UNLIMITED).y==19 && control(IDC_TRANSFER_SPEED_ENABLE).y==32 &&
            control(IDC_TRANSFER_SPEED_VALUE).y==32 && control(IDC_TRANSFER_SPEED_VALUE).width==34 &&
            control(IDC_TRANSFER_SPEED_UNITS).width==35,"host speed-limit input grid");
        Check(control(IDOK).x==33 && control(IDCANCEL).x==92 && control(IDHELP).x==151 &&
            control(IDHELP).y==67,"host OK/Cancel/Help footer");
    }
    if(dialog==IDD_PREVIEW) {
        auto control=[&](DWORD id)->const Control& { for(const auto& c:controls) if(c.id==id) return c; throw std::runtime_error("missing preview control"); };
        const auto& profile=control(IDC_PROFILE_MENU);
        Check((profile.style&BS_ICON) && (profile.style&WS_TABSTOP) && !profile.text.empty(),"icon-only accessible profile button");
        Check(profile.y==control(IDC_LEFT).y && profile.x>control(IDC_BROWSE_RIGHT).x+control(IDC_BROWSE_RIGHT).width && profile.x+profile.width==width-8,"profiles at far right of directory row");
        for(const auto& c:controls) Check(c.id!=IDC_PROFILE && c.id!=IDC_PROFILE_SAVE,"no separate profile row in preview");
        const auto& left=control(IDC_LEFT);const auto& right=control(IDC_RIGHT);
        Check(left.y==right.y && left.x+left.width<right.x,"roots side by side without overlap");
        Check(left.width==right.width,"equally sized root inputs");
        for(const auto* root:{&left,&right})Check(root->type==0x85 &&
            (root->style&3)==CBS_DROPDOWN && (root->style&CBS_AUTOHSCROLL) && (root->style&WS_TABSTOP),
            "both roots use native editable directory-history combos");
        for(auto pair:{std::pair<DWORD,DWORD>{IDC_LEFT,IDC_BROWSE_LEFT},{IDC_RIGHT,IDC_BROWSE_RIGHT}}) {
            const auto& edit=control(pair.first);const auto& browse=control(pair.second);
            Check(browse.y==edit.y && browse.x==edit.x+edit.width+4 && browse.width==14,"native adjacent folder browse button");
        }
        Check(control(IDC_MASK).x<control(IDC_RECURSIVE).x && control(IDC_MASK).width<=60,"narrow mask at left of scan options");
        for(DWORD id:{IDC_CONTENT,IDC_IGNORE}) Check(control(id).y==control(IDC_RECURSIVE).y,"first compact scan row");
        for(DWORD id:{IDC_SELECTED,IDC_EMPTY}) Check(control(id).y==control(IDC_ASYMMETRIC).y,"second compact scan row");
        Check(control(IDC_ASYMMETRIC).y==control(IDC_RECURSIVE).y+13,"native compact scan row spacing");
        Check(control(IDC_ASYMMETRIC).x==control(IDC_RECURSIVE).x &&
              control(IDC_SELECTED).x==control(IDC_CONTENT).x &&
              control(IDC_EMPTY).x==control(IDC_IGNORE).x,"aligned scan option columns");
        Check(control(IDC_COMPARE).x==control(IDC_SYNCHRONIZE).x &&
            control(IDC_COMPARE).y<control(IDC_SYNCHRONIZE).y &&
            control(IDCANCEL).x>control(IDC_STOP).x+control(IDC_STOP).width &&
            control(IDC_SETTINGS).x==control(IDCANCEL).x &&
            control(IDC_SETTINGS).y==control(IDC_COMPARE).y && control(IDCANCEL).y==control(IDC_SYNCHRONIZE).y,
            "Settings and Close aligned beside Compare and Synchronize");
        for(auto pair:{std::pair<DWORD,DWORD>{IDC_COMPARE,IDC_STOP},{IDC_SYNCHRONIZE,IDC_STOP_SYNC}}) {
            const auto& start=control(pair.first);const auto& stop=control(pair.second);
            Check(stop.y==start.y && stop.x==start.x+start.width && stop.height==start.height,"joined native start/Stop parts without a gap");
            Check(stop.width==14 && stop.width<start.width/2 && (stop.style&BS_ICON)!=0 && !stop.text.empty(),"small icon-only Stop part retains accessible name");
        }
        Check(control(IDCANCEL).x+control(IDCANCEL).width==width-8,"Close in top-right operation group");
        for(DWORD id:{IDC_EQUAL,IDC_DIFFERENT,IDC_SINGLE,IDC_TORIGHT,IDC_TOLEFT}) {
            const auto& filter=control(id);
            Check((filter.style&BS_ICON)!=0 && (filter.style&BS_PUSHLIKE)!=0 && (filter.style&BS_TYPEMASK)==BS_CHECKBOX &&
                (filter.style&WS_TABSTOP)!=0 && filter.height==control(IDC_COMPARE).height && filter.width==14 && !filter.text.empty(),
                "compact native icon toggle retains accessible name");
        }
        Check(control(IDC_EQUAL).y==control(IDC_DIFFERENT).y && control(IDC_EQUAL).y==control(IDC_SINGLE).y &&
            control(IDC_TORIGHT).y==control(IDC_TOLEFT).y && control(IDC_TORIGHT).y>control(IDC_EQUAL).y &&
            control(IDC_TORIGHT).x==control(IDC_EQUAL).x && control(IDC_TOLEFT).x==control(IDC_DIFFERENT).x,"filters in two aligned rows");
        Check(control(IDC_EQUAL).x>width/3 && control(IDC_TOLEFT).x<control(IDC_SYNCHRONIZE).x,"filters between center and operation group");
        Check(control(IDC_LIST).height>height*3/4 && control(IDC_LIST).y+control(IDC_LIST).height==control(IDC_STATUS).y && control(IDC_LIST).x==0 && control(IDC_LIST).width==width,"file list touches side edges and status bar");
        for(const auto& c:controls) Check(c.id!=IDC_ACTION && c.id!=IDC_APPLY && c.id!=IDC_SUMMARY && c.id!=IDC_COPY_NEW && c.id!=IDC_OVERWRITE && c.id!=IDC_SAVE_ORIGINALS && c.id!=IDC_DELETE_FILES && c.text!=L"Show:","secondary commands live in menus, no filter label");
        for(const auto& c:controls) Check(c.id!=IDC_KEEP_ORIGINALS && c.id!=IDC_RECOVERY_ROOT,"recovery settings only in preferences");
    }
    if(dialog==IDD_STORED_ORIGINALS) {
        for(const auto& c:controls)Check(c.id!=IDC_STORED_COPY_ORIGINAL && c.id!=IDC_STORED_COPY_SAVED,"clipboard commands stay in the stored-item context menu, without duplicate buttons");
        for(int id:{IDC_STORED_OPEN_ORIGINAL,IDC_STORED_OPEN_SAVED}) {
            const auto at=std::find_if(controls.begin(),controls.end(),[&](const Control& c){return c.id==DWORD(id);});
            Check(at!=controls.end() && at->text.size()>=3 && at->text.compare(at->text.size()-3,3,L"...")==0,"directory-opening buttons have ellipses");
        }
    }
    if(dialog==IDD_APPEARANCE) {
        auto control=[&](DWORD id)->const Control& {for(const auto& c:controls) if(c.id==id) return c;throw std::runtime_error("missing preference control");};
        const auto& rowColors=control(IDC_COLOR_ROWS);
        Check(rowColors.x==159 && rowColors.y==control(IDC_ACTION_LABELS).y &&
            (rowColors.style&BS_TYPEMASK)==BS_AUTOCHECKBOX && (rowColors.style&WS_TABSTOP),
            "row text coloring is keyboard accessible in the existing appearance row");
        const auto& sideNames=control(IDC_SIDE_NAMES);
        Check(sideNames.x==159 && sideNames.y==control(IDC_COLUMN_FIRST+3).y && sideNames.width==140 &&
            (sideNames.style&BS_TYPEMASK)==BS_AUTOCHECKBOX,"side label option fills the unused settings grid cell");
        const auto& relativeSize=control(IDC_RELATIVE_SIZES);
        const auto& relativeTime=control(IDC_RELATIVE_TIMES);
        Check(relativeSize.y==relativeTime.y && relativeSize.x==7 && relativeTime.x==159 &&
            relativeSize.y>control(IDC_COLUMN_FIRST+3).y && relativeTime.y+relativeTime.height<control(IDC_KEEP_ORIGINALS).y,
            "relative display options share a compact row below optional columns");
        for(int i=0;i<7;++i) {
            const auto& column=control(IDC_COLUMN_FIRST+i);
            Check(column.y>control(IDC_COLOR_RESET).y && column.y+column.height<control(IDC_KEEP_ORIGINALS).y &&
                column.width==140 && (column.style&BS_AUTOCHECKBOX)==BS_AUTOCHECKBOX,"compact optional columns between appearance and recovery settings");
        }
        Check(control(IDC_COLOR_BUTTON_FIRST).y==control(IDC_COLOR_BUTTON_FIRST+4).y &&
            control(IDC_COLOR_BUTTON_FIRST+4).x>control(IDC_COLOR_BUTTON_FIRST).x,"two columns of color choices");
        Check(control(IDC_KEEP_ORIGINALS).y>control(IDC_COLOR_BUTTON_FIRST+3).y,"recovery settings below colors");
        const auto& root=control(IDC_RECOVERY_ROOT);const auto& browse=control(IDC_BROWSE_RECOVERY);
        Check(root.width>=190,"usable Unicode recovery path editor");
        Check(browse.y==root.y && browse.x==root.x+root.width+4 && browse.width==14,"native adjacent recovery browse button");
        const auto& reset=control(IDC_COLOR_RESET);
        Check((reset.text==L"Restore defa&ult colors" || reset.text==L"Obnovit výchozí &barvy") && reset.x+reset.width==width-7 && reset.y>control(IDC_COLOR_BUTTON_FIRST+3).y,"color-only reset caption, right aligned below color grid");
    }
    if(dialog==IDD_PROFILES) {
        auto control=[&](DWORD id)->const Control& {for(const auto& c:controls) if(c.id==id) return c;throw std::runtime_error("missing profile detail");};
        for(DWORD id:{IDC_PROFILE_LEFT,IDC_PROFILE_RIGHT,IDC_PROFILE_MASK})
            Check(control(id).type==0x81 && (control(id).style&ES_READONLY) && (control(id).style&ES_AUTOHSCROLL) && (control(id).style&WS_TABSTOP),"complete profile paths and masks are selectable read-only text");
        for(int i=0;i<5;++i) {
            Check(control(IDC_PROFILE_OPTION_FIRST+i).y==control(IDC_PROFILE_FILTER_FIRST+i).y,"comparison and filter details share compact rows");
            Check(control(IDC_PROFILE_OPTION_FIRST+i).x<control(IDC_PROFILE_FILTER_FIRST+i).x,"all profile switches visible in two columns");
        }
        Check(control(IDC_PROFILE_MASK).y>control(IDC_PROFILE_RIGHT).y && control(IDC_PROFILE_MASK).y<control(IDC_PROFILE_OPTION_FIRST).y,"mask precedes the complete boolean profile details");
    }
    for (int dpi : {96, 120, 144, 192, 240})
    {
        HDC dc = CreateCompatibleDC(nullptr); Check(dc != nullptr, "measurement DC");
        HFONT font = CreateFontW(-MulDiv(points, dpi, 72), 0, 0, 0, weight, italic, FALSE, FALSE,
            charset, OUT_DEFAULT_PRECIS, CLIP_DEFAULT_PRECIS, DEFAULT_QUALITY, DEFAULT_PITCH, face.c_str());
        Check(font != nullptr, "DPI font"); HGDIOBJ old = SelectObject(dc, font);
        TEXTMETRICW metrics{}; SIZE alphabet{};
        Check(GetTextMetricsW(dc, &metrics) != FALSE, "font metrics");
        Check(GetTextExtentPoint32W(dc, L"ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz", 52, &alphabet) != FALSE, "dialog base units");
        int baseX = (alphabet.cx / 26 + 1) / 2, baseY = metrics.tmHeight;
        bool fits = true;
        if(dialog==IDD_PROFILES) {
            for(int id:{IDS_PROFILE_ON,IDS_PROFILE_OFF}) {
                const wchar_t* value=nullptr;int count=LoadStringW(GetModuleHandleW(nullptr),id,reinterpret_cast<LPWSTR>(&value),0);
                SIZE textSize{};Check(count>0 && GetTextExtentPoint32W(dc,value,count,&textSize),"localized profile state text present");
                Check(textSize.cx<=MulDiv(33,baseX,4),"both actual localized profile states fit their value column");
            }
        }
        std::vector<RECT> bounds;
        for (const auto& c : controls)
        {
            // Combo height includes the open dropdown, not only its closed face.
            int h = c.type == 0x85 ? 14 : c.height;
            fits &= c.x >= 0 && c.y >= 0 && c.x + c.width <= width && c.y + h <= height;
            RECT box{MulDiv(c.x, baseX, 4), MulDiv(c.y, baseY, 8),
                MulDiv(c.x + c.width, baseX, 4), MulDiv(c.y + h, baseY, 8)};
            for (const RECT& other : bounds) { RECT intersection{}; fits &= !IntersectRect(&intersection, &box, &other); }
            bounds.push_back(box);
            if (c.text.empty() || (c.type==0x80 && (c.style&BS_ICON))) continue;
            auto text = Caption(c.text); SIZE size{};
            if(c.id==IDC_PROPOSAL_WARNING){RECT measured{0,0,box.right-box.left,0};
                DrawTextW(dc,text.c_str(),int(text.size()),&measured,DT_CALCRECT|DT_WORDBREAK|DT_NOPREFIX);
                Check(measured.bottom<=box.bottom-box.top,"manual-proposal warning wraps within compact dialog at requested DPI");continue;}
            Check(GetTextExtentPoint32W(dc, text.c_str(), int(text.size()), &size) != FALSE, "caption metrics");
            int padding = c.type == 0x80 ? MulDiv((c.style & 0xf) == BS_AUTOCHECKBOX ? 20 : 12, dpi, 96) : 0;
            if (size.cx + padding > MulDiv(c.width, baseX, 4) || size.cy > MulDiv(h, baseY, 8))
            { std::wcerr << L"DPI " << dpi << L": clipped caption " << c.text << L"\n"; fits = false; }
        }
        if(dialog==IDD_PREVIEW) {
            // The host's Plugin Manager has a single 273-DLU description field.
            const wchar_t* description=nullptr;
            const int length=LoadStringW(nullptr,IDS_DESCRIPTION,reinterpret_cast<LPWSTR>(&description),0);
            SIZE descriptionSize{};
            Check(length>0 && GetTextExtentPoint32W(dc,description,length,&descriptionSize),"plugin description metrics");
            Check(descriptionSize.cx<=MulDiv(273,baseX,4),"localized description fits native Plugin Manager width");
            auto box=[&](DWORD id) {
                for(size_t i=0;i<controls.size();++i) if(controls[i].id==id) return bounds[i];
                throw std::runtime_error("missing responsive layout control");
            };
            const RECT anchor=box(IDC_EQUAL),compare=box(IDC_COMPARE),sync=box(IDC_SYNCHRONIZE);
            const int gap=MulDiv(4,baseX,4),side=compare.bottom-compare.top;
            const int extra=MulDiv(300,dpi,96);
            bool layoutOK=true;int transitions=0;bool previous=false;
            for(int dx=0;dx<=extra;++dx) {
                const auto items=dirsync::FilterBounds(anchor,compare,sync,gap,dx);
                const bool single=items[4].top==compare.top;
                if(single!=previous) ++transitions;
                previous=single;
                for(size_t i=0;i<items.size();++i) {
                    const auto& filterBox=items[i];
                    layoutOK &= filterBox.right-filterBox.left==side && filterBox.bottom-filterBox.top==side &&
                        filterBox.top==(single || i<3?compare.top:sync.top) && filterBox.left>=anchor.left &&
                        filterBox.right+gap<=compare.left+dx;
                    for(size_t j=0;j<i;++j) {RECT intersection{};layoutOK &= !IntersectRect(&intersection,&filterBox,&items[j]);}
                }
                const auto restored=dirsync::FilterBounds(anchor,compare,sync,gap,0);
                layoutOK &= restored[4].top==sync.top;
            }
            Check(layoutOK,"responsive filters remain square, aligned and nonoverlapping at every pixel width");
            Check(transitions==1 && previous,"exactly one two-row to one-row transition at requested font DPI");
            Check(side>=MulDiv(16,dpi,96)+MulDiv(2,dpi,96),"scaled filter icon fits inside square button");
            std::cout<<dpi<<" DPI: responsive filter boundary and return passed\n";
        }
        SelectObject(dc, old); DeleteObject(font); DeleteDC(dc);
        Check(fits, "dialog bounds and captions fit at requested font DPI");
        std::cout << dpi << " DPI: compiled dialog geometry and caption metrics passed\n";
    }
}
}
int main()
{
    try {
        // The 0.16 host reloads registered metadata into 260-byte buffers.
        // A longer description installs successfully but drops the plugin on restart.
        for(int id:{IDS_NAME,IDS_DESCRIPTION,IDS_MENU}) {
            const wchar_t* text=nullptr;
            int n=LoadStringW(GetModuleHandleW(nullptr),id,reinterpret_cast<LPWSTR>(&text),0);
            Check(n>0,"registration metadata present");
            int bytes=WideCharToMultiByte(CP_UTF8,WC_ERR_INVALID_CHARS,text,n,nullptr,0,nullptr,nullptr);
            Check(bytes>0 && bytes<260,"registration metadata fits existing host UTF-8 limit including terminator");
        }
        for(int id:{IDS_MENU_PLAN,IDS_MENU_SUMMARY,IDS_MENU_SAVE,IDS_MENU_COPY_NEW,IDS_MENU_OVERWRITE,
            IDS_MENU_DELETE_FILES,IDS_TIP_STOP_COMPARE,IDS_TIP_STOP_SYNC,IDS_FILTER_EQUAL,IDS_FILTER_DIFFERENT,
            IDS_FILTER_SINGLE,IDS_FILTER_RIGHT,IDS_FILTER_LEFT,IDS_OPTIONS_PENDING,IDS_TIP_SCAN_OPTIONS}) {
            const wchar_t* text=nullptr;
            Check(LoadStringW(GetModuleHandleW(nullptr),id,reinterpret_cast<LPWSTR>(&text),0)>0,"menu captions and filter/Stop tooltips shipped in language resource");
        }
        auto text=[](int id) {
            const wchar_t* value=nullptr;int n=LoadStringW(GetModuleHandleW(nullptr),id,reinterpret_cast<LPWSTR>(&value),0);
            Check(n>0,"localized relative metadata string present");return std::wstring(value,size_t(n));
        };
        Check(text(IDS_HELP_LANGUAGE)==L"english" || text(IDS_HELP_LANGUAGE)==L"czech","local help language resource is a supported folder");
        Check(!text(IDS_HELP_UNAVAILABLE).empty(),"missing-help explanation localized");
        Check(std::wstring(dirsync::HelpLanguage(L"czech"))==L"czech","Czech help follows plugin language");
        Check(std::wstring(dirsync::HelpLanguage(L"../outside"))==L"english","unrecognized language cannot escape help directory");
        Check(std::wstring(dirsync::HelpPage(0))==L"index.htm","unknown help context opens local contents");
        Check(std::wstring(dirsync::HelpPage(IDH_DIRSYNC_PROGRESS))==L"hh/dirsync/progress.htm","speed/progress context maps to authored topic");
        Check(std::wstring(dirsync::HelpPage(IDH_DIRSYNC_RECOVERY))==L"hh/dirsync/recovery.htm","recovery context maps to authored topic");
        Check(dirsync::InformationHelpContext(IDS_SYNC_CONFIRM)==IDH_DIRSYNC_SYNCHRONIZATION,"synchronization details open synchronization help");
        Check(dirsync::InformationHelpContext(IDS_UI_COPY_RESULT)==IDH_DIRSYNC_SYNCHRONIZATION,"new-item result opens operation help");
        Check(dirsync::InformationHelpContext(IDS_UI_SAVE_CONFIRM)==IDH_DIRSYNC_RECOVERY,"save-original confirmation opens recovery help");
        Check(dirsync::InformationHelpContext(IDS_STORED_SAVED)==IDH_DIRSYNC_RECOVERY && dirsync::InformationHelpContext(IDS_STORED_RUN)==IDH_DIRSYNC_RECOVERY,"stored session and item details open recovery help");
        Check(dirsync::InformationHelpContext(IDS_UI_PLAN)==IDH_DIRSYNC_RESULTS,"proposal summary retains results help");
        for(int id:{IDS_COLUMN_NAME,IDS_COLUMN_SIZE,IDS_COLUMN_MODIFIED}) Check(!text(id).empty(),"short column captions localized");
        const auto duration=dirsync::RelativeDuration(937840000000,
            {text(IDS_DURATION_DAY),text(IDS_DURATION_HOUR),text(IDS_DURATION_MINUTE),text(IDS_DURATION_SECOND)},text(IDS_DURATION_SUBSECOND));
        Check(duration==L"1 d 2 h 3 min 4 s","localized duration units");
        for(int id:{IDS_REL_LARGER,IDS_REL_SMALLER,IDS_REL_NEWER,IDS_REL_OLDER}) {
            const auto pattern=text(id);Check(pattern.find(L"{0}")!=std::wstring::npos,"localized difference template has substitution");
            Check(dirsync::RelativeValue(pattern,L"123").find(L"123")!=std::wstring::npos,"localized difference substitution");
        }
        for(int id=IDS_STATUS_COPIED;id<=IDS_STATUS_BLOCKED;++id)
            Check(!text(id).empty() && text(id).find(L'|')==std::wstring::npos,"individual status metrics localized without pipe separators");
        for(int id=IDS_PLAN_HELP_SUMMARY;id<=IDS_PLAN_HELP_SCOPE;++id)
            Check(!text(id).empty(),"plan menu explanations and recovery/scope details localized");
        for(int id=IDS_IMMEDIATE_MENU;id<=IDS_IMMEDIATE_EMPTY;++id) Check(!text(id).empty(),"immediate removal strings localized");
        for(int id=IDS_PROFILE_PANELS;id<=IDS_PROFILE_TIP;++id) Check(!text(id).empty(),"profile interface fully localized");
        for(int id=IDS_SYNC_COMMAND;id<=IDS_SYNC_REPLACED;++id) Check(!text(id).empty(),"combined synchronization strings localized");
        for(int id=IDS_STORED_DATE;id<=IDS_STORED_ERROR;++id)Check(!text(id).empty(),"stored originals interface localized");
        for(int id=IDS_REPORT_EXPORT;id<=IDS_REPORT_HELP;++id)Check(!text(id).empty(),"report export interface localized");
        for(int id=IDS_PROGRESS_PREPARE;id<=IDS_STORED_OPEN_SAVED_MENU;++id)Check(!text(id).empty(),"transfer progress and explicit recovery menu actions localized");
        Test(IDD_PROPOSAL_DISCARD);Test(IDD_SYNC_CONFIRMATION);Test(IDD_OPERATION_ERROR);
        for(int id=IDS_ERROR_WAIT;id<=IDS_SYNC_INCOMPLETE;++id)Check(!text(id).empty(),"operation-error strings localized");
        Check(!text(IDS_TRANSFER_CANCEL_CONFIRM).empty(),"transfer cancellation question localized");
        Test(IDD_TRANSFER_PROGRESS);
        Test(IDD_TRANSFER_SPEED);
        Test(IDD_STORED_ORIGINALS);
        Test(IDD_PREVIEW); Test(IDD_INFORMATION);Test(IDD_APPEARANCE);Test(IDD_PROFILE_NAME);Test(IDD_PROFILES);Test(IDD_PROFILE_CLOSE); std::cout << checks << " resource/layout checks passed\n"; return 0;
    }
    catch (const std::exception& e) { std::cerr << "FAILED: " << e.what() << "\n"; return 1; }
}
