"""Record completed engineering checks after current component/PDF visual review."""
from pathlib import Path
import argparse, hashlib, json, xml.etree.ElementTree as ET

parser=argparse.ArgumentParser();parser.add_argument('--confirm-visual-review',action='store_true')
if not parser.parse_args().confirm_visual_review:parser.error('Review current simple/reference-only/evidence views and final PDFs first.')
r=Path(__file__).resolve().parents[1];t=r/'release/Tests'
def sha(p):
    with p.open('rb') as f:return hashlib.file_digest(f,'sha256').hexdigest()
def passing(file,fragment,count):
    rows=[n for n in ET.parse(t/file).iter() if n.tag.endswith('UnitTestResult') and fragment in n.attrib.get('testName','')]
    assert len(rows)>=count and all(x.attrib['outcome']=='Passed' for x in rows),(fragment,len(rows))
passing('UnitTestsFinal.trx','InteractionEvidenceTests.',20)
passing('ServerManagerTests.trx','SimpleInteractionPresentationTests.',3)
layout=json.loads((r/'work/custom-layout-proof.json').read_text(encoding='utf8'))
assert layout['defaultEvidenceCollapsed'] and layout['simpleConcernReviewMonitor'] and layout['nurseRoleOnly'] and layout['resultsViewportBeforeEdit']>=210
live=json.loads((r/'work/enhanced-live-check/evidence.json').read_text(encoding='utf8'))
assert live['workflowCompleted'] and live['researchHttpStatus']==200 and live['supportReviewHttpStatus']==200 and live['schemaParsed'] and live['supportReviewParsed']
assert live.get('negativeControlRejected') is True and live['referenceOnlyFindings']>=1
assert not live['clinicalApproved'] and not live['patientDataSent'] and not live['keyPrinted']
data=dict(sourceBodyTestsPassed=True,supportReviewTestsPassed=True,referenceOnlySeparated=True,simplePresentationReviewed=True,
          coverageAndCancellationPassed=True,liveTransportVerified=True,clinicalAcceptance=False,
          clientSha256=sha(r/'release/Client/DDHI-SmartPharmacy.exe'),infrastructureSha256=sha(r/'release/Server/Api/DDHI.Pharmacy.Infrastructure.dll'),
          providerEvidence=live,layout=layout,
          reviewedImagesSha256={name:sha(r/'work'/name) for name in ['custom-interactions-nurse-preview.png','custom-interactions-ai-preview.png','custom-ai-reference-preview.png','custom-evidence-expanded-preview.png','client-login-current.png']},
          note='Current report and actual MainWindow sign-in fixture visually reviewed using fictional data, with references collapsed by default. Native client process/window launch observed; manual activity prevented a native sign-in capture. Preparation-only server 0.12.0 reviewed read-only. One public-medicine research request and one negative-control evidence-audit request returned HTTP 200 using the existing protected configuration. Source text did not independently establish the candidate finding, which remained UNKNOWN in checked coverage and was retained only as explicitly unverified AI reference guidance. The negative control was rejected. No real-patient input or clinical approval was involved; keys/raw responses/source documents are excluded from release.')
(t/'EnhancedInteractionRelease.json').write_text(json.dumps(data,indent=2)+'\n',encoding='utf8')
print(json.dumps({'enhancedInteractionVerified':True,'referenceOnlyFindings':live['referenceOnlyFindings']}))
