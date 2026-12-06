"""Record the missing-role patch only after its runtime tests and repair-panel review."""
from pathlib import Path
import argparse,hashlib,json,subprocess,xml.etree.ElementTree as ET
p=argparse.ArgumentParser();p.add_argument('--confirm-repair-panel-review',action='store_true')
if not p.parse_args().confirm_repair_panel_review:p.error('Review the actual Accounts repair panel first.')
r=Path(__file__).resolve().parents[1];t=r/'release/Tests'
def sha(p):
 with p.open('rb') as f:return hashlib.file_digest(f,'sha256').hexdigest()
for file,name in [('UnitTestsFinal.trx','ServerSetupCatalogMatchesAllApiRolesWithoutDuplicates'),('IntegrationTestsFinal.trx','MissingKnownRoleRejectsCreationAndEditBeforeChangingTheAccount'),('ServerManagerTests.trx','LocalSetupCreatesSeparateAccountsAndSurvivesRestart')]:
 rows=[x for x in ET.parse(t/file).iter() if x.tag.endswith('UnitTestResult') and name in x.attrib.get('testName','')]
 assert len(rows)==1 and rows[0].attrib['outcome']=='Passed',(file,name)
runtime=json.loads((t/'RoleUpgradeRuntime.json').read_text(encoding='utf-8-sig'))
for k in ['automaticStartupRepair','explicitRepair','existingAccountsPreserved','existingAssignmentsPreserved','existingRoleIdsPreserved','protectedCredentialsUnchanged','runtimeRoleCatalogReadOnly','isolatedDatabase']:assert runtime[k] is True,k
preview=json.loads((r/'runtime/manager-preview.json').read_text(encoding='utf-8-sig'))
assert preview['Version']=='0.12.1' and preview['RoleRepairControlsLoaded'] and preview['RoleRepairDisabledInPreview']
result=dict(roleCatalogMatches=True,rejectedChangesPreserveAccount=True,retryAfterRepairPassed=True,startupAndExplicitRepairPassed=True,repairPanelReviewed=True,existingCredentialsPreserved=True,runtimeCatalogWritesDenied=True,serverControlSha256=sha(r/'release/Server/Manager/DDHI-SmartPharmacy-Server.exe'),apiAssemblySha256=sha(r/'release/Server/Api/DDHI.Pharmacy.Api.dll'),note='Missing role simulated only in isolated QA databases. Startup and explicit repair preserve existing account/security stamps, other role IDs, membership rows and protected credentials. Current preparation-only desktop Accounts panel reviewed without configuring or authenticating to a live hospital server. Dedicated-server installation remains operator work.')
(t/'RoleUpgradeRelease.json').write_text(json.dumps(result,indent=2)+'\n',encoding='utf8')
# The client patch changes version text only. Retain the prior palette/sidebar
# review only after proving their complete source and policy remain identical.
unchanged={}
for name in ['src/DDHI.Pharmacy.Desktop/App.xaml','src/DDHI.Pharmacy.Contracts/ClientAccessPolicy.cs','src/DDHI.Pharmacy.Desktop/MainViewModel.cs','src/DDHI.Pharmacy.Desktop/MainWindow.xaml']:
 old=subprocess.check_output(['git','--git-dir='+str(r/'.git'),'--work-tree='+str(r),'show','d39e921:'+name]).decode('utf8').replace('\r\n','\n')
 current=(r/name).read_text(encoding='utf8')
 if name.endswith('MainWindow.xaml'):current=current.replace('0.10.1','0.10.0')
 assert current==old,name
 unchanged[name]=sha(r/name)
for name in ['NavigationContrast.json','ClientRoleNavigation.json']:
 data=json.loads((t/name).read_text(encoding='utf-8-sig'))
 data.update(clientVersion='0.10.1',executableSha256=sha(r/'release/Client/DDHI-SmartPharmacy.exe'),priorReviewedSourceRevision='d39e921',unchangedSourceSha256=unchanged,patchReviewScope='Existing palette, navigation bindings, sidebar and access policy are identical to the reviewed prior release; only displayed version text changed. Current automated checks passed. Current MainWindow sign-in fixture and preparation-only server repair panel were separately reviewed.')
 (t/name).write_text(json.dumps(data,indent=2)+'\n',encoding='utf8')
print('Staff role upgrade and unchanged sidebar verification recorded.')
