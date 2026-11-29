# SPDX-License-Identifier: GPL-2.0-or-later
"""Resource-only GDI caption metrics, not live GUI/DPI acceptance or automation."""
import argparse,ctypes as C,json,math,sys
from ctypes import wintypes as W
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2];sys.path.insert(0,str(ROOT/'tools/localization'))
from pe_resources import model
class SIZE(C.Structure):_fields_=[('cx',W.LONG),('cy',W.LONG)]
class TM(C.Structure):_fields_=[(n,W.LONG) for n in ['h','ascent','descent','internal','external','ave','max','weight','overhang','x','y']]+[(n,W.WCHAR) for n in ['first','last','default','breakchar']]+[(n,W.BYTE) for n in ['italic','underlined','strike','pitch','charset']]
u=C.WinDLL('user32',use_last_error=True);g=C.WinDLL('gdi32',use_last_error=True)
u.GetDC.argtypes=[W.HWND];u.GetDC.restype=W.HDC;u.ReleaseDC.argtypes=[W.HWND,W.HDC]
g.CreateFontW.argtypes=[C.c_int]*5+[W.DWORD]*8+[W.LPCWSTR];g.CreateFontW.restype=W.HFONT
g.SelectObject.argtypes=[W.HDC,W.HGDIOBJ];g.SelectObject.restype=W.HGDIOBJ;g.DeleteObject.argtypes=[W.HGDIOBJ]
g.GetTextExtentPoint32W.argtypes=[W.HDC,W.LPCWSTR,C.c_int,C.POINTER(SIZE)];g.GetTextMetricsW.argtypes=[W.HDC,C.POINTER(TM)]
u.DrawTextW.argtypes=[W.HDC,W.LPCWSTR,C.c_int,C.POINTER(W.RECT),W.UINT]
def captions(text):return text.replace('&&','\0').replace('&','').replace('\0','&')
def audit(directory,dpis=(96,144,192)):
 ratios={};issues=[];count=0
 for lang in json.loads((ROOT/'localization/languages.json').read_text(encoding='utf8'))['languages']:
  if lang['name'] in ['english','czech']:continue
  rs=model(directory/'lang'/(lang['name']+'.slg'));strings={(r['name']-1)*16+i:t for r in rs if r['type']==6 for i,t in enumerate(r['data']) if t}
  for dpi in dpis:
   dc=u.GetDC(None)
   for r in rs:
    if r['type']!=5:continue
    d=r['data'];points,weight,italic,charset=d['font'];font=g.CreateFontW(-int(points*dpi/72+.5),0,0,0,weight,italic,0,0,1,0,0,0,0,d['font_name']);assert font
    previous=g.SelectObject(dc,font);size=SIZE();tm=TM();g.GetTextMetricsW(dc,C.byref(tm));g.GetTextExtentPoint32W(dc,'ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz',52,C.byref(size));base_x=(size.cx//26+1)//2;base_y=tm.h
    for control_index,c in enumerate(d['controls']):
     text=c['text'];cls=c['window_class'];ident=c['id'];style=c['style'];x,y,w,h=c['rect']
     if not isinstance(text,str) or cls not in ({'ordinal':0x80},{'ordinal':0x82}):continue
     if cls=={'ordinal':0x80} and style&0x40 or r['name']==100 and ident in [114,115,116,117,118,598]:continue
     alternatives=[text]
     if r['name']==700 and ident==725:alternatives.append(strings[727])
     if ident in range(618,628):alternatives.extend([strings[628],strings[629]])
     if ident==799:alternatives.extend([strings[808],strings[809]])
     if not any(alternatives):continue
     for text in alternatives:
      text=captions(text);g.GetTextExtentPoint32W(dc,text,len(text),C.byref(size));padding=(20 if style&15 in [2,3,4,5,6,9] else 12)*dpi/96 if cls=={'ordinal':0x80} else 0
      available=w*base_x/4;required=size.cx+padding
      if cls=={'ordinal':0x82} and h>=16:
       rect=W.RECT(0,0,int(available),0);u.DrawTextW(dc,text,len(text),C.byref(rect),0x400|0x10|0x800)
       if rect.bottom<=h*base_y/8:required=available
      count+=1
      ratio=required/max(1,available)
      if required>available+1:
       ratios[(lang['name'],r['name'])]=max(ratio,ratios.get((lang['name'],r['name']),1))
       issues.append(dict(language=lang['name'],dialog=r['name'],index=control_index,id=ident,dpi=dpi,text=text,ratio=round(ratio,3),width=w,needed=int(math.ceil(required*4/base_x))+2))
    g.SelectObject(dc,previous);g.DeleteObject(font)
   u.ReleaseDC(None,dc)
 return count,ratios,issues
if __name__=='__main__':
 parser=argparse.ArgumentParser(description=__doc__)
 parser.add_argument('--directory',type=Path,default=ROOT/'out/bin/Release_x64/dirsync')
 parser.add_argument('--output',type=Path,default=ROOT/'out/localization-layout.json')
 args=parser.parse_args()
 count,ratios,issues=audit(args.directory)
 args.output.parent.mkdir(parents=True,exist_ok=True)
 args.output.write_text(json.dumps({'checks':count,'issues':issues},ensure_ascii=False,indent=2)+'\n',encoding='utf8')
 print('Caption checks',count,'issues',len(issues),'dialogs',len(ratios))
 if issues:print(json.dumps(sorted(issues,key=lambda x:-x['ratio'])[:15],ensure_ascii=True,indent=2));raise SystemExit(1)
