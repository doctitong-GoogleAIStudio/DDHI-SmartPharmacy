"""Record reviewed checker layouts and engineering evidence; never clinical acceptance."""
from pathlib import Path
import argparse, hashlib, json, xml.etree.ElementTree as ET

parser=argparse.ArgumentParser()
parser.add_argument('--confirm-visual-review',action='store_true')
if not parser.parse_args().confirm_visual_review:
    parser.error('Review the current checker, identity/account dialogs, native windows and PDF renders first.')
root=Path(__file__).resolve().parents[1]
tests=root/'release/Tests'
def sha(path):
    with path.open('rb') as stream:return hashlib.file_digest(stream,'sha256').hexdigest()
def passed(file,fragment,minimum=1):
    rows=[x for x in ET.parse(tests/file).iter() if x.tag.endswith('UnitTestResult') and fragment in x.attrib.get('testName','')]
    assert len(rows)>=minimum and all(x.attrib['outcome']=='Passed' for x in rows),fragment
passed('UnitTestsFinal.trx','CustomInteractionTests.',18)
for name in ['InteractionRoleCanCheckUnlistedMedicinesButCannotAccessOtherModules',
             'NurseStationCapOverridesAdminRoleAndIgnoresForgedWorkstationAndForwardedHeaders',
             'CustomChecksDoNotCreateDispensingAssessmentsOrPersistMedicineBodies',
             'CustomReferenceChecksUsePublishedRulesAndExpandCombinationProducts',
             'MalformedCustomNamesAndUnconfirmedInputsAreRejected']:
    passed('IntegrationTestsFinal.trx',name)
passed('ServerManagerTests.trx','InteractionClientTests.',2)
layout=json.loads((root/'work/custom-layout-proof.json').read_text(encoding='utf8'))
assert all(layout[x] is True for x in ['actualMainWindow','nurseRoleOnly','externalAndUnlistedEntries','combinationExpanded','draftsSeparated','referenceOnly','noNetworkOrAuthentication'])
assert layout['resultsViewportBeforeEdit']>=210
runtime=json.loads((tests/'CustomInteractionRuntime.json').read_text(encoding='utf-8-sig'))
assert all(runtime[x] is True for x in ['publishedRuntimeRole','newRoleSeeded','designationLoaded','restrictedRoleDenied','externalCatalogNotRequired','settingsChangeAndRestoreWithoutDelete','referenceOnly'])
assert runtime['apiAssemblySha256'].lower()==sha(root/'release/Server/Api/DDHI.Pharmacy.Api.dll')
live=json.loads((root/'work/custom-live-check/evidence.json').read_text(encoding='utf8'))
assert live['externalIdentityVerified'] and live['researchHttpStatus']==200 and live['combinationParsed']
assert not live['patientDataSent'] and not live['keyPrinted'] and not live['clinicalApproved']
images=['custom-interactions-nurse-preview.png','custom-interactions-entry-preview.png','custom-interactions-ai-preview.png','custom-medicine-identity-preview.png','custom-unlisted-identity-preview.png','account-editor-preview.png']
sources=['CustomInteractionView.cs','InteractionMedicineWindow.cs','MainViewModel.cs','MainWindow.InteractionStation.cs','UserEditWindow.cs']
data=dict(restrictedApiAndRolesPassed=True,outsideCatalogPassed=True,ingredientExpansionPassed=True,
          privateReferenceOnlyPassed=True,sourceValidationPassed=True,layoutsReviewed=True,
          externalTransportVerified=True,clinicalAcceptance=False,hardwareAttestation=False,
          clientSha256=sha(root/'release/Client/DDHI-SmartPharmacy.exe'),
          apiAssemblySha256=sha(root/'release/Server/Api/DDHI.Pharmacy.Api.dll'),
          infrastructureSha256=sha(root/'release/Server/Api/DDHI.Pharmacy.Infrastructure.dll'),
          serverControlSha256=sha(root/'release/Server/Manager/DDHI-SmartPharmacy-Server.exe'),
          layout=layout,livePublicMedicineCheck=live,
          reviewedImagesSha256={name:sha(root/'work'/name) for name in images},
          sourceSha256={name:sha(root/'src/DDHI.Pharmacy.Desktop'/name) for name in sources},
          note='Current automated checks plus packaged-runtime HTTPS/grant verification. '
          'Synthetic WPF fixtures only in screenshots. One public-medicine combination request '
          'previously verified transport, structured parsing and source attribution, not clinical correctness. Current enhanced workflow evidence is recorded separately. '
          'Provider response and keys are excluded from release. Nurse-station policy binds a reserved '
          'direct private IPv4 connection; hospital network/address controls and physical acceptance remain pending.')
(tests/'CustomInteractionRelease.json').write_text(json.dumps(data,indent=2)+'\n',encoding='utf8')
print(json.dumps({'customInteractionsVerified':True,'resultViewport':layout['resultsViewportBeforeEdit']}))
