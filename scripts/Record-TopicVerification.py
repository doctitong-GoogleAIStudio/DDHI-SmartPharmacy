"""Record topic/research evidence only after synthetic and native visual review."""
from pathlib import Path
import hashlib,json,xml.etree.ElementTree as ET,argparse
parser=argparse.ArgumentParser();parser.add_argument('--confirm-visual-review',action='store_true');args=parser.parse_args()
if not args.confirm_visual_review:parser.error('Complete native research-setup and topic screenshot review first.')
r=Path(__file__).resolve().parents[1];t=r/'release/Tests'
def sha(p):
 with p.open('rb') as stream:return hashlib.file_digest(stream,'sha256').hexdigest()
for filename,fragment,minimum in [('UnitTestsFinal.trx','ClinicalResearchTests.',18),('ServerManagerTests.trx','ClinicalTopicPresentationTests.',5),('IntegrationTestsFinal.trx','GenericAndBrandDirectoriesCanUseCatalog',1),('IntegrationTestsFinal.trx','ResearchDisabledReturnsUsefulError',1)]:
 rows=[n for n in ET.parse(t/filename).iter() if n.tag.endswith('UnitTestResult') and fragment in n.attrib.get('testName','')];assert len(rows)>=minimum and all(n.attrib['outcome']=='Passed' for n in rows),(filename,fragment,len(rows))
proof=json.loads((r/'work/topic-selection-proof.json').read_text(encoding='utf8'));assert proof and all(proof.values())
proof.update(topicLayoutsReviewed=True,serverSetupReviewed=True,researchTestsPassed=True,clientSha256=sha(r/'release/Client/DDHI-SmartPharmacy.exe'),apiAssemblySha256=sha(r/'release/Server/Api/DDHI.Pharmacy.Api.dll'),managerSha256=sha(r/'release/Server/Manager/DDHI-SmartPharmacy-Server.exe'),liveProviderVerified=False,keyExtractedFromOtherApp=False,approvedClinicalCorpus=False,reviewedImagesSha256={n:sha(r/'work'/n) for n in ['clinical-interactions-preview.png','clinical-allergy-preview.png','clinical-renal-preview.png']},note='Actual WPF control with synthetic HTTP handler confirmed single-click selection, selection retention and topic-only contents. Published Server Control Research setup inspected read-only; current client sign-in reviewed as an actual MainWindow fixture while native capture was interrupted by manual input; no key entered, security setting changed or live clinical operation automated. This synthetic gallery makes no live provider call; the separate ResearchDisplayFix evidence records the public-generic live request and corrected-parser replay. Existing clinical publication and dispensing safeguards remain separate.')
(t/'TopicReferenceRelease.json').write_text(json.dumps(proof,indent=2)+'\n',encoding='utf8');print(json.dumps(proof,indent=2))
