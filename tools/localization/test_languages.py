# SPDX-License-Identifier: GPL-2.0-or-later
"""Independent archive/PE/metadata checks for every declared language."""
import argparse,json,re,struct
from pathlib import Path
from pe_resources import model,resources as raw_resources
from test_archive import parse,ui_rows,quoted

ROOT=Path(__file__).resolve().parents[2]
TOKENS=re.compile(r'\{[^{}]+\}|%(?:\d+\$)?[-+#0 ]*(?:\d+|\*)?(?:\.(?:\d+|\*))?(?:hh|ll|I64|[hljztL])?[diouxXfFeEgGaAcspn%]')
def check_tokens(a,b):
 x=TOKENS.findall(a);y=TOKENS.findall(b)
 assert sorted(t for t in x if t.startswith('{'))==sorted(t for t in y if t.startswith('{'))
 assert [t for t in x if t.startswith('%')]==[t for t in y if t.startswith('%')]
 assert len(re.findall(r'(?<!&)&(?!&)',a))==len(re.findall(r'(?<!&)&(?!&)',b)),('Mnemonic count',a,b)

def version(data,at=0):
 start=at;length,count,typ=struct.unpack_from('<HHH',data,at);at+=6
 # Search on UTF-16 boundaries, not across the high byte of the final character.
 end=at
 while data[end:end+2]!=b'\0\0':end+=2
 key=data[at:end].decode('utf-16-le');at=(end+2+3)&~3
 size=count*(2 if typ==1 else 1);value=data[at:at+size];at+=size;children={}
 while ((at+3)&~3)+6<=start+length:
  at=(at+3)&~3;k,v,c,next_at=version(data,at);assert k not in children;children[k]=(v,c);at=next_at
 return key,value,children,start+length

def main():
 p=argparse.ArgumentParser();p.add_argument('--directory',type=Path,default=ROOT/'out/bin/Release_x64/dirsync');a=p.parse_args()
 catalog=json.loads((ROOT/'localization/languages.json').read_text(encoding='utf8'))
 english=model(a.directory/'lang/english.slg');ds={r['name']:r['data'] for r in english if r['type']==5}
 ss={(r['name']-1)*16+i:t for r in english if r['type']==6 for i,t in enumerate(r['data']) if t}
 count=0;rows=0
 for lang in catalog['languages']:
  name=lang['name']
  if name=='english':continue
  archive=parse((ROOT/'localization'/name/'dirsync.slt').read_text(encoding='utf-8-sig'))
  metadata=dict(line.split(',',1) for line in archive['TRANSLATION'])
  assert metadata['LANGID']==str(lang['langId']);assert metadata['AUTHOR']=='"Michal Várady"'
  resources=model(a.directory/'lang'/(name+'.slg'));loaded={}
  for r in resources:
   if r['type'] in (5,6):assert r['language']==lang['langId'];count+=1
   if r['type']==5:
    d=r['data'];source=ds[r['name']];out=[(d['rect'][2:],quoted(d['title']))]
    for i,c in enumerate(d['controls']):
     original=source['controls'][i];assert c['id']==original['id'];count+=1
     key=60000+i if c['id']==0xffffffff else c['id'];out.append(([key,*c['rect']],quoted(c['text']) if isinstance(c['text'],str) else ''))
     check_tokens(original['text'] if isinstance(original['text'],str) else '',c['text'] if isinstance(c['text'],str) else '');count+=1
     assert not c['ex_style']&0x400000 # no WS_EX_LAYOUTRTL/mirroring of physical panes
     if name!='czech':
      expected=original['ex_style']|(0x2000 if lang['rtl'] and c['window_class'] in ({'ordinal':0x80},{'ordinal':0x82}) else 0)
      assert c['ex_style']==expected
    check_tokens(source['title'],d['title'])
    assert out==ui_rows(archive['DIALOG '+str(r['name'])]),name
    rows+=len(out);count+=2
   elif r['type']==6:
    for i,text in enumerate(r['data']):
     if text:loaded[(r['name']-1)*16+i]=text
  expected={}
  for section,data in archive.items():
   if section.startswith('STRINGTABLE '):
    for numbers,text in ui_rows(data):assert numbers[0] not in expected;expected[numbers[0]]=text
  assert set(loaded)==set(ss)==set(expected)
  for ident,text in loaded.items():
   assert quoted(text)==expected[ident];check_tokens(ss[ident],text);count+=2
  assert loaded[821]==lang['help']==('czech' if name=='czech' else 'english')
  rows+=len(expected)
  _,fixed,nodes,_=version(next(data for typ,key,language,data in raw_resources(a.directory/'lang'/(name+'.slg')) if typ==16))
  strings=nodes['StringFileInfo'][1]['040904b0'][1];translation=nodes['VarFileInfo'][1]['Translation'][0]
  assert struct.unpack('<HH',translation)==(lang['langId'],1200)
  for key,value in [('InternalName',name.upper()),('OriginalFilename',name.upper()+'.SLG'),('SLGAuthor','Michal Várady'),('SLGWeb','github.com/majklvi/salamander-directory-sync')]:
   assert strings[key][0].decode('utf-16-le').rstrip('\0')==value;count+=1
  comment=strings['SLGComment'][0].decode('utf-16-le').rstrip('\0')
  assert comment==metadata['COMMENT'][1:-1]
  if lang['status']=='machine-draft':assert 'not native-reviewed' in comment
  count+=4
 print(f'Language archive/PE PASS: {count} checks; {rows} UI rows in all 32 translated languages; metadata, tokens, mnemonics, help and RTL boundaries.')
if __name__=='__main__':main()
