# SPDX-FileCopyrightText: 2026 Michal Várady
# SPDX-License-Identifier: GPL-2.0-or-later
"""Import complete offline text dictionaries into new SLT archives.

Maintenance only: no network calls, no translation service/build dependency.
The dictionaries contain public English text -> machine draft text. Existing
reviewed English/Czech resources are never replaced by this operation.
"""
import argparse,json,re
from pathlib import Path
from pe_resources import model
from test_archive import parse,ui_rows,quoted

ROOT=Path(__file__).resolve().parents[2]
TOKENS=re.compile(r'\{[^{}]+\}|%(?:\d+\$)?[-+#0 ]*(?:\d+|\*)?(?:\.(?:\d+|\*))?(?:hh|ll|I64|[hljztL])?[diouxXfFeEgGaAcspn%]')

def tokens(text):
 found=TOKENS.findall(text)
 return sorted(t for t in found if t.startswith('{')),[t for t in found if t.startswith('%')]

def main():
 p=argparse.ArgumentParser(description=__doc__)
 p.add_argument('--drafts',type=Path,required=True)
 p.add_argument('--english',type=Path,default=ROOT/'out/bin/Release_x64/dirsync/lang/english.slg')
 p.add_argument('--languages',help='Comma-separated new languages to import; existing outputs are never replaced')
 args=p.parse_args()
 catalog=json.loads((ROOT/'localization/languages.json').read_text(encoding='utf8'))
 reference=parse((ROOT/'localization/czech/dirsync.slt').read_text(encoding='utf-8-sig'))
 resources=model(args.english)
 dialogs={r['name']:r['data'] for r in resources if r['type']==5}
 strings={(r['name']-1)*16+i:s for r in resources if r['type']==6 for i,s in enumerate(r['data']) if s}
 context=(ROOT/'localization/czech/english-ui.sha256').read_bytes()
 for language in catalog['languages']:
  name=language['name']
  if name in ['english','czech']:continue
  if args.languages and name not in args.languages.split(','):continue
  target=ROOT/'localization'/name
  if target.exists():raise ValueError('Refusing to replace an existing translation: '+name)
  draft=json.loads((args.drafts/(name+'.json')).read_text(encoding='utf8'))
  overrides=json.loads((ROOT/'localization/draft-overrides.json').read_text(encoding='utf8'))
  draft.update({source:values[name] for source,values in overrides.items() if name in values})
  def translate(source):
   if not source:return ''
   text=draft[source]
   if not text or tokens(source)!=tokens(text) or re.search(r'ZXQ\s*\d|QXZ|\[DS\d',text,re.I):
    raise ValueError('Invalid/missing translated text: '+name+' '+source)
   return text
  out=['[EXPORTINFO]',*reference['EXPORTINFO'],'','[TRANSLATION]',f'LANGID,{language["langId"]}',
       'AUTHOR,"Michal Várady"','WEB,"github.com/majklvi/salamander-directory-sync"',
       f'COMMENT,"{language["nativeName"]} — machine translation; not native-reviewed"','']
  for section,rows in reference.items():
   if section in ['EXPORTINFO','TRANSLATION']:continue
   out.append('['+section+']')
   parsed=ui_rows(rows)
   if section.startswith('DIALOG '):
    dialog=dialogs[int(section.split()[1])]
    source_texts=[dialog['title']]+[c['text'] if isinstance(c['text'],str) else '' for c in dialog['controls']]
   else:source_texts=[strings[n[0]] for n,t in parsed]
   for (numbers,old),source in zip(parsed,source_texts,strict=True):
    text=translate(source)
    if section.startswith('STRINGTABLE') and numbers[0]==821:text='english'
    out.append(','.join(map(str,numbers))+',1,"'+quoted(text)+'"')
   out.append('')
  target.mkdir()
  (target/'dirsync.slt').write_bytes(b'\xef\xbb\xbf'+('\r\n'.join(out)+'\r\n').encode('utf8'))
  # Reuse the reviewed context, never bless a new English source implicitly.
  # The normal compiler rechecks this digest against current English resources.
  (target/'english-ui.sha256').write_bytes(context)
  print(name,'complete archive generated')

if __name__=='__main__':main()
