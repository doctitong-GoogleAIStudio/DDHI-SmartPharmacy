from pathlib import Path
import json,zipfile
r=Path(__file__).resolve().parents[1];source=r/'deployment/chatgpt-plugin/ddhi-drug-interaction';manifest=json.loads((source/'plugin.json').read_text(encoding='utf-8-sig'))
assert manifest['$schema']=='https://agent-plugins.org/schemas/1.0.0/plugin.schema.json'
assert len(manifest['extensions']['com.openai']['interface']['shortDescription'])<=30
skill=(source/'skills/ddhi-interaction-review/SKILL.md').read_text(encoding='utf-8-sig');assert skill.startswith('---\n') and 'name: ddhi-interaction-review' in skill and 'submit_interaction_answer' in skill
out=r/'release/Plugins';out.mkdir(exist_ok=True);archive=out/'DDHI-ChatGPT-Plugin-Prepared.zip'
with zipfile.ZipFile(archive,'w',zipfile.ZIP_DEFLATED) as z:
 for p in source.rglob('*'):
  if p.is_file():
   assert p.suffix.lower() not in ['.pfx','.p12','.dpapi','.key']
   z.write(p,p.relative_to(source))
with zipfile.ZipFile(archive) as z:assert z.testzip() is None and 'plugin.json' in z.namelist() and 'mcp.json' not in z.namelist()
print('Prepared skill plugin verified; authenticated gateway connection remains pending.')
