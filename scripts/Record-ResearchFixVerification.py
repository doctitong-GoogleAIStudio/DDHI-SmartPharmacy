"""Record the research patch after reviewing the actual WPF and native previews."""
from pathlib import Path
import argparse, hashlib, json, xml.etree.ElementTree as ET

parser = argparse.ArgumentParser()
parser.add_argument('--confirm-visual-review', action='store_true')
if not parser.parse_args().confirm_visual_review:
    parser.error('Review the native windows, topic screenshots and PDF renders first.')
root = Path(__file__).resolve().parents[1]
tests = root / 'release/Tests'

def sha(path):
    with path.open('rb') as stream:
        return hashlib.file_digest(stream, 'sha256').hexdigest()

def passed(fragment, minimum=1):
    rows = [n for n in ET.parse(tests/'UnitTestsFinal.trx').iter()
            if n.tag.endswith('UnitTestResult') and fragment in n.attrib.get('testName', '')]
    assert len(rows) >= minimum and all(n.attrib['outcome']=='Passed' for n in rows), fragment

passed('PdfPageFragmentsResolveToTheSameReturnedDocument')
passed('CitationQueriesStillIdentifyDifferentDocuments')
passed('UnknownTopicWithUnverifiedReferenceDoesNotRejectOtherTopics')
passed('ProviderFailuresExplainTheActionWithoutEchoingSecrets', 4)
layout = json.loads((root/'work/research-layout-proof.json').read_text(encoding='utf8'))
assert layout['visibleResearchBanner'] and layout['moreToolsCollapsed']
assert layout['fullMainWindow'] and layout['fixtureHasNoPublishedMonograph']
assert layout['referenceViewportHeight'] >= 235
live = json.loads((root/'work/research-live-check/live-evidence.json').read_text(encoding='utf8'))
assert live['ModelAccessHttpStatus']==live['ResearchHttpStatus']==200
assert live['RealResponseParsed'] and live['Topics']==14 and live['Sources']>0
assert not live['ClinicalContentApproved'] and not live['SecretPrinted']
data = dict(pdfFragmentCitationRegressionPassed=True, unknownCitationRegressionPassed=True,
    actionableErrorsPassed=True, visibleBannerReviewed=True, expandedViewportReviewed=True,
    realResponseReplayPassed=True, keyAndModelAccessVerified=True, noClinicalApprovalByAI=True,
    clientSha256=sha(root/'release/Client/DDHI-SmartPharmacy.exe'),
    apiAssemblySha256=sha(root/'release/Server/Api/DDHI.Pharmacy.Api.dll'),
    managerSha256=sha(root/'release/Server/Manager/DDHI-SmartPharmacy-Server.exe'),
    layout=layout, providerCheck=live,
    reviewedImagesSha256={n:sha(root/'work'/n) for n in [
        'clinical-interactions-preview.png','clinical-allergy-preview.png','clinical-renal-preview.png']},
    note='One public-generic request using the operator-installed protected key returned HTTP 200. '
    'The corrected parser replayed the already received response without a second paid request. '
    'No patient data was used. Real response content and credentials are excluded from release. '
    'Topic-only UI and current MainWindow sign-in were reviewed with synthetic fixtures; preparation-only '
    'server Research setup were inspected without staff authentication or configuration changes. '
    'This validates integration and presentation, not drug accuracy, clinical approval or hospital acceptance.')
(tests/'ResearchDisplayFix.json').write_text(json.dumps(data, indent=2)+'\n', encoding='utf8')
print(json.dumps({'researchFixVerified':True,'topicsReplayed':live['Topics'],
                  'referenceViewportHeight':layout['referenceViewportHeight']}))
