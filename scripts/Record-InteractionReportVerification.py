"""Current clinical report release gate. Prior release evidence remains historical.
Run only after inspecting the actual native report, all print-page renders and both final manuals.
No clinical acceptance or live-provider verification is inferred from software fixtures.
"""
from pathlib import Path
import argparse,hashlib,json,re,xml.etree.ElementTree as ET
from pypdf import PdfReader
ap=argparse.ArgumentParser()
for flag in ['native','print','manual']:ap.add_argument('--confirm-'+flag+'-review',action='store_true')
a=ap.parse_args()
assert a.confirm_native_review and a.confirm_print_review and a.confirm_manual_review,'Complete the three visual reviews first.'
r=Path(__file__).resolve().parents[1];out=r/'release/Tests'
def sha(p):
 with p.open('rb') as f:return hashlib.file_digest(f,'sha256').hexdigest()
def results(name):
 tree=ET.parse(out/name);rows=[x for x in tree.iter() if x.tag.endswith('UnitTestResult')];assert rows and all(x.attrib['outcome']=='Passed' for x in rows),name
 return rows
suites={n:results(n) for n in ['UnitTestsFinal.trx','IntegrationTestsFinal.trx','RestoredDatabaseFinal.trx','ServerManagerTests.trx','ClientSessionTests.trx']}
def checked(suite,fragment,minimum):assert len([x for x in suites[suite] if fragment in x.attrib.get('testName','')])>=minimum,fragment
checked('UnitTestsFinal.trx','OfficialLabelReviewTests.',19)
checked('UnitTestsFinal.trx','InteractionClinicalReportTests.',28)
checked('UnitTestsFinal.trx','InteractionStructuredEvidenceTests.',6)
checked('UnitTestsFinal.trx','ProfessionalAndJournalReferencesAreAvailableBeyondGovernmentSources',3)
checked('IntegrationTestsFinal.trx','AlternativeStockSubtractsReservationsAndExpiredStockWithoutChangingInventory',1)
checked('IntegrationTestsFinal.trx','ClinicalReportsArePrivateAndAvailableToCheckerOnlyUsers',1)
checked('ServerManagerTests.trx','SevenSectionPresentationTests.',6)
checked('ServerManagerTests.trx','InteractionEntryTests.',3)
checked('ClientSessionTests.trx','SessionRenewalTests.',6)
checked('IntegrationTestsFinal.trx','RefreshPreservesLoginOwnershipAndFixedShiftDeadline',1)
checked('IntegrationTestsFinal.trx','RefreshRejectsTamperingEndedShiftAndChangedRoles',1)
checked('IntegrationTestsFinal.trx','OfficialLabelReviewPackSupportsIndependentGovernanceInIsolatedQaOnly',1)
checked('UnitTestsFinal.trx','CsvByteLimitIncludesUtf8Encoding',1)
runtime=json.loads((out/'ClinicalReferenceRuntime.json').read_text(encoding='utf-8-sig'));assert runtime['noClinicalSeed'] is True
pack=r/'database/clinical-evidence/ddhi-official-label-review-2026-12-08.json';p=json.loads(pack.read_text(encoding='utf8'));assert len(p['Rules'])==10 and len(p['CumulativeRules'])==5 and len(p['Sources'])==19 and not p['Products'] and len(p['Monographs'])==10
assert 'UNAPPROVED' in p['Version']
manifest=json.loads((pack.parent/'source-manifest-2026-12-08.json').read_text());assert len(manifest)==19 and all(m['verifiedAtAsiaManila']=='2026-12-08' and len(m['sha256'])==64 for m in manifest)
assert pack.with_suffix('.json.sha256').read_text().split()[0]==sha(pack)
manuals={}
for name,folder in [('DDHI-SmartPharmacy-Complete-User-Manual.pdf','manual-review-usability'),('DDHI-Drug-Reference-Guide.pdf','guide-review-usability')]:
 pdf=r/'release/Documentation'/name;reader=PdfReader(pdf);pages=list((r/'work'/folder).glob('page-*.png'));assert len(reader.pages)==len(pages)>0
 text=' '.join(page.extract_text() for page in reader.pages);assert 'Seven-section interaction reports' in text and 'unapproved' in text.lower()
 assert '0.11.1' in text and '0.13.1' in text and '0.9.1' in text
 manuals[name]=dict(pages=len(reader.pages),bookmarks=len(reader.outline),sha256=sha(pdf),renderSha256={x.name:sha(x) for x in pages})
proof=json.loads((r/'work/report-print-review/proof.json').read_text());assert proof['noPatientData'] and proof['noPublication'];assert proof['pages']==len(list((r/'work/report-print-review').glob('page-*.png')))>0
native=json.loads((r/'work/report-native-review.json').read_text());assert native['reportWindowObserved'] and native['clinicalSectionsObserved'] and native['noHospitalServerChanges']
images=['report-summary.png','report-magnitude.png','report-alternatives.png','report-footer.png'];assert all((r/'work'/x).stat().st_size>1000 for x in images)
paths=['Client/DDHI-SmartPharmacy.exe','Server/Api/DDHI.Pharmacy.Api.dll','Server/Api/DDHI.Pharmacy.Infrastructure.dll','Server/Api/DDHI.Pharmacy.Application.dll','Server/Api/DDHI.Pharmacy.Contracts.dll','Server/Manager/DDHI-SmartPharmacy-Server.exe','Documentation/DDHI-SmartPharmacy-Complete-User-Manual.pdf','Documentation/DDHI-Drug-Reference-Guide.pdf','Database/clinical-evidence/'+pack.name]
for assembly in ['Application','Contracts','Infrastructure']:
 assert sha(r/'release/Server/Api'/('DDHI.Pharmacy.'+assembly+'.dll'))==sha(r/'tests/UnitTests/bin/Release/net10.0'/('DDHI.Pharmacy.'+assembly+'.dll')),'Published library differs from the tested unit library: '+assembly
sourcefiles=[*r.glob('src/*/Interaction*Report*.cs'),*r.glob('src/*/ClinicalReportValidation.cs'),r/'scripts/Make-ClinicalLabelReview.py',r/'src/DDHI.Pharmacy.Desktop/CustomInteractionView.cs',r/'src/DDHI.Pharmacy.Desktop/CustomInteractionClinicalReports.cs',r/'src/DDHI.Pharmacy.Desktop/MainViewModel.cs',r/'src/DDHI.Pharmacy.Desktop/MainViewModel.Session.cs',r/'src/DDHI.Pharmacy.Api/SessionRefreshEndpoints.cs',r/'src/DDHI.Pharmacy.Api/Program.cs',r/'src/DDHI.Pharmacy.Infrastructure/InteractionResearchService.cs',r/'src/DDHI.Pharmacy.Infrastructure/ClinicalResearchService.cs']
report=dict(medicineEntryRegressionPassed=True,singleClickCheckPassed=True,automaticSessionRenewalPassed=True,broaderMedicalReferenceContractPassed=True,allAutomatedChecksPassed=True,sevenSectionPresentationPassed=True,officialLabelRegressionsPassed=True,nativeReportReviewed=True,printPagesReviewed=True,manualPagesReviewed=True,sourceProvenanceVerified=True,noAutomaticClinicalPublication=True,componentVersions=dict(client='0.11.1',api='0.9.1',serverControl='0.13.1'),tests={k:len(v) for k,v in suites.items()},manuals=manuals,printPreviewPages=proof['pages'],reviewedImagesSha256={x:sha(r/'work'/x) for x in images},sourceSha256={x.relative_to(r).as_posix():sha(x) for x in sourcefiles},artifactSha256={x:sha(r/'release'/x) for x in paths},providerProtocol='clinical-report-v4',providerContractFixtureTestsPassed=True,liveProviderProtocolVerified=False,priorProviderEvidence='Historical protocol-v2 evidence only; not relabelled as live-v4 acceptance.',clinicalAcceptance=False,comprehensiveCoverage=False,unapprovedReviewPack=True,productionPublicationPerformed=False,cleanSeparateServerAcceptance=False,systemPdfSaveDialogAccepted=False,printReviewScope='Paginated WPF document and export policy verified; physical printing and the Windows PDF save dialog remain operator acceptance.',noNewPaidProvider=True,limitations='Official-label factual regression checks and synthetic software/UI tests are not hospital clinical approval. New live provider protocol and dedicated-server acceptance remain pending. No local server research key was installed, printed or replaced. Existing API/web-search charges apply.')
(out/'InteractionReportRelease.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf8')
print(json.dumps(dict(tests=report['tests'],manuals={k:v['pages'] for k,v in manuals.items()},clinicalAcceptance=False,liveProviderProtocolVerified=False)))
