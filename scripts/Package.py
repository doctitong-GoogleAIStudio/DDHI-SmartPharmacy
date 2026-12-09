from pathlib import Path
import datetime
import hashlib
import json
import shutil
import xml.etree.ElementTree as ET
import zipfile

ROOT = Path(__file__).resolve().parents[1]
RELEASE = ROOT / 'release'
ARCHIVE = RELEASE / 'DDHI-SmartPharmacy-Windows11-Release.zip'


def sha(path):
    with path.open('rb') as stream:
        return hashlib.file_digest(stream, 'sha256').hexdigest()


def test_result(name):
    node = ET.parse(RELEASE / 'Tests' / name).getroot()
    counters = next(x for x in node.iter() if x.tag.endswith('Counters'))
    result = {k: int(counters.attrib[k]) for k in ('total', 'passed', 'failed')}
    if result['failed'] or result['total'] != result['passed']:
        raise RuntimeError(f'Tests are not all passing: {name}: {result}')
    return result


def main():
    for path in RELEASE.rglob('*'):
        if path.is_file() and (path.suffix.lower() in ('.pfx', '.p12', '.dpapi') or path.name == 'PG_VERSION'):
            raise RuntimeError(f'Private key, credential store or database data found in release: {path}')
    executables = [
        'Client/DDHI-SmartPharmacy.exe',
        'Installers/DDHI-SmartPharmacy-Setup-x64.exe',
        'Installers/DDHI-SmartPharmacy-Server-Setup-x64.exe',
        'Server/Api/DDHI.Pharmacy.Api.exe',
        'Server/Worker/DDHI.Pharmacy.Worker.exe',
        'Server/Tools/DDHI.Pharmacy.Tools.exe',
        'Server/Manager/DDHI-SmartPharmacy-Server.exe',
        'Server/PostgreSQL/bin/postgres.exe',
    ]
    for name in executables:
        path = RELEASE / name
        with path.open('rb') as stream:
            if stream.read(2) != b'MZ':
                raise RuntimeError(f'Not a Windows executable: {path}')
        if path.stat().st_size < 10000:
            raise RuntimeError(f'Unexpected executable size: {path}')
    for name in ('Installation Guide', 'Administrator Guide', 'Pharmacy User Manual',
                 'Barcode Scanner Setup', 'Cerebro Integration Guide',
                 'Workstation Deployment Guide', 'Backup Recovery Guide', 'DDHI-Server-and-Client-Connection-Guide', 'DDHI-SmartPharmacy-Complete-User-Manual', 'DDHI-Drug-Reference-Guide'):
        with (RELEASE / 'Documentation' / (name + '.pdf')).open('rb') as stream:
            if stream.read(5) != b'%PDF-':
                raise RuntimeError(f'Invalid PDF: {name}')
    if sha(ROOT / 'assets/branding/DIDH LOGO.jpg') != sha(RELEASE / 'Branding/DIDH LOGO.jpg'):
        raise RuntimeError('Original hospital logo differs from the release copy.')
    results = {
        'unit': test_result('UnitTestsFinal.trx'),
        'integration': test_result('IntegrationTestsFinal.trx'),
        'restoredDatabase': test_result('RestoredDatabaseFinal.trx'),
        'serverManager': test_result('ServerManagerTests.trx'),
        'clientSessions': test_result('ClientSessionTests.trx'),
    }
    # Current release gates are consolidated; older JSON files retain their original
    # hashes and historical scope rather than being relabelled as current/live proof.
    evidence = {}
    gates = {
        'AutomaticInteractionRelease.json': ['allAutomatedChecksPassed','completeOriginalPreservationPassed','legacyFragmentPipelineDisabled','automaticNarrativeTransportPassed','pluginProtocolPassed','roleAndWorkstationPolicyPassed','encryptedOptInHistoryPassed','profileIsolationPassed','nativeReportReviewed','printPagesReviewed','manualPagesReviewed','noAutomaticClinicalPublication'],
        'ChatGptBrowserRuntime.json': ['publishedRuntimeRole','restrictedClinicalAccess','apiFallbackDisabled','outsideCatalogAccepted','completeOriginalPreserved','encryptedHistoryRoundtrip','syntheticFixtureOnly','automaticConsentEnforced','pluginAuthenticationEnforced'],
        'BackupRestore.json': ['backupAuthenticated','restoreSucceeded','countsMatch'],
        'PublishedServerSmoke.json': ['httpsHealth','testCertificatePinned','anonymousDenied','bootstrapSucceeded','staffAuthentication','accessTokenRefresh','catalogAndReceiving','auditChainValid','workerStarted'],
        'RoleUpgradeRuntime.json': ['automaticStartupRepair','explicitRepair','existingAccountsPreserved','existingAssignmentsPreserved','existingRoleIdsPreserved','protectedCredentialsUnchanged','runtimeRoleCatalogReadOnly','isolatedDatabase'],
        'CustomInteractionRuntime.json': ['publishedRuntimeRole','newRoleSeeded','designationLoaded','restrictedRoleDenied','externalCatalogNotRequired','settingsChangeAndRestoreWithoutDelete','referenceOnly'],
        'InstallerPayloadSmoke.json': ['clientPayloadVerified','serverPayloadVerified','serverSupplementalPayloadVerified'],
    }
    for filename, required in gates.items():
        data=json.loads((RELEASE/'Tests'/filename).read_text(encoding='utf-8-sig'))
        if any(data.get(k) is not True for k in required):raise RuntimeError('Incomplete current release evidence: '+filename)
        evidence[filename]=data
    report=evidence['AutomaticInteractionRelease.json']
    for name,digest in report['artifactSha256'].items():
        if sha(RELEASE/name)!=digest:raise RuntimeError('Report review is stale: '+name)
    for filename in ['RoleUpgradeRuntime.json','CustomInteractionRuntime.json','ChatGptBrowserRuntime.json']:
        if evidence[filename]['apiAssemblySha256'].lower()!=sha(RELEASE/'Server/Api/DDHI.Pharmacy.Api.dll'):raise RuntimeError('Runtime evidence is stale: '+filename)
    installers=evidence['InstallerPayloadSmoke.json']
    for key,name in [('clientInstallerSha256',executables[1]),('serverInstallerSha256',executables[2])]:
        if installers[key].lower()!=sha(RELEASE/name):raise RuntimeError('Installer comparison is stale: '+name)
    audit = json.loads((RELEASE / 'Tests/DependencyAudit.json').read_text(encoding='utf-8-sig'))
    if audit.get('problems'):
        raise RuntimeError('Dependency audit did not complete successfully.')
    for project in audit.get('projects', []):
        for framework in project.get('frameworks', []):
            for package in framework.get('topLevelPackages', []) + framework.get('transitivePackages', []):
                if package.get('vulnerabilities'):
                    raise RuntimeError(f'Unresolved package advisory: {package.get("id")}')

    for name in ('INITIAL_AUDIT.md', 'ARCHITECTURE.md', 'IMPLEMENTATION_PLAN.md',
                 'DATA_OWNERSHIP.md', 'CEREBRO_INTEGRATION_ASSUMPTIONS.md',
                 'RISK_REGISTER.md', 'RELEASE_STATUS.md', 'SERVER_DESKTOP_SETUP.md', 'SERVER_CLIENT_CONNECTION_GUIDE.md'):
        shutil.copy2(ROOT / 'docs' / name, RELEASE / 'Documentation' / name)
    shutil.copy2(ROOT / 'README.md', RELEASE / 'README.md')
    shutil.copy2(ROOT / 'LICENSE.txt', RELEASE / 'LICENSE.txt')
    shutil.copy2(ROOT / 'THIRD_PARTY_NOTICES.md', RELEASE / 'THIRD_PARTY_NOTICES.md')

    # Archive source only. Never package live databases, backup files, credentials or caches.
    source_archive = RELEASE / 'DDHI-SmartPharmacy-Source.zip'
    source_files = []
    for directory in ('assets', 'src', 'tests', 'database', 'installer', 'deployment', 'scripts', 'docs', 'samples'):
        for path in (ROOT / directory).rglob('*'):
            if path.is_file() and not any(p in ('bin', 'obj', '__pycache__') for p in path.relative_to(ROOT).parts):
                source_files.append(path)
    for name in ('AGENTS.md', '.gitignore', '.gitattributes', 'README.md', 'LICENSE.txt', 'THIRD_PARTY_NOTICES.md',
                 'DDHI.SmartPharmacy.sln', 'Directory.Build.props', 'global.json', 'NuGet.Config', 'TEMP-openai-migration-ledger.md'):
        source_files.append(ROOT / name)
    with zipfile.ZipFile(source_archive, 'w', zipfile.ZIP_DEFLATED, compresslevel=6) as archive:
        for path in sorted(source_files):
            archive.write(path, 'DDHI-SmartPharmacy-Source/' + path.relative_to(ROOT).as_posix())

    timestamp = datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=8))).isoformat()
    manifest = {
        'application': 'DDHI Smart Pharmacy Barcode Manager',
        'version': '0.14.0-complete-reports-and-chatgpt-plugin', 'components': {'client': '0.12.0', 'clientInstaller': '0.12.0', 'api': '0.10.0', 'worker': '0.4.0', 'serverControl': '0.14.0', 'serverInstaller': '0.14.0', 'postgresql': '17.12'}, 'classification': 'Hospital evaluation build; production acceptance pending',
        'hospital': 'Digos Doctors Hospital, Inc.',
        'developer': 'Vicente C. Cavalida Jr. MD', 'verifiedAtAsiaManila': timestamp,
        'tests': results, 'evidence': evidence,
        'artifacts': [{'path': name, 'bytes': (RELEASE / name).stat().st_size,
                       'sha256': sha(RELEASE / name)} for name in executables],
        'sourceSha256': sha(source_archive),
        'productionAccepted': False, 'liveCerebroEnabled': False,
        'clinicalDatasetValidated': False, 'comprehensiveClinicalCoverage': False, 'externalAIEnabled': False, 'externalResearchAvailable': True, 'liveExternalResearchVerified': False, 'providerProtocol': 'Automatic narrative Responses API plus optional website and prepared plugin', 'consumerSubmissionAutomatic': False, 'consumerAnswerExtractionAutomatic': False, 'consumerSessionAcceptance': False, 'pluginGatewayConfigured': False, 'pluginInstalledInChatGpt': False, 'automaticNarrativeAvailable': True, 'liveProviderProtocolAcceptance': 'Unrelated API topic research only; consumer workflow operator acceptance pending', 'unapprovedClinicalReviewPackIncluded': True,
        'cleanMachineInstallerAcceptance': False, 'physicalScannerAcceptance': False,
    }
    (RELEASE / 'Checksums/ReleaseVerification.json').write_text(json.dumps(manifest, indent=2) + '\n', encoding='utf-8')
    files = sorted(p for p in RELEASE.rglob('*') if p.is_file()
                   and p != ARCHIVE and not p.name.endswith('.partial') and p.parent.name != 'Checksums'
                   and (p.parent != RELEASE/'Installers' or p.relative_to(RELEASE).as_posix() in executables))
    files.append(RELEASE / 'Checksums/ReleaseVerification.json')
    sums = ''.join(f'{sha(path)}  {path.relative_to(RELEASE).as_posix()}\n' for path in sorted(files))
    (RELEASE / 'Checksums/SHA256SUMS.txt').write_text(sums, encoding='utf-8')
    files.append(RELEASE / 'Checksums/SHA256SUMS.txt')
    partial = ARCHIVE.with_suffix('.zip.partial')
    with zipfile.ZipFile(partial, 'w', zipfile.ZIP_DEFLATED, compresslevel=3) as archive:
        for path in sorted(files):
            archive.write(path, 'DDHI-SmartPharmacy-Release/' + path.relative_to(RELEASE).as_posix())
    with zipfile.ZipFile(partial) as archive:
        bad = archive.testzip()
        if bad:
            raise RuntimeError(f'Release ZIP CRC check failed: {bad}')
    partial.replace(ARCHIVE)
    digest = sha(ARCHIVE)
    (RELEASE / 'Checksums' / (ARCHIVE.name + '.sha256')).write_text(f'{digest}  {ARCHIVE.name}\n', encoding='utf-8')
    # Independently verify every checksum in the manifest after packaging.
    for line in sums.splitlines():
        expected, name = line.split('  ', 1)
        if sha(RELEASE / name) != expected:
            raise RuntimeError(f'Post-package checksum mismatch: {name}')
    print(json.dumps({'release': str(ARCHIVE), 'bytes': ARCHIVE.stat().st_size,
                      'sha256': digest, 'filesVerified': len(files), 'tests': results}, indent=2))


if __name__ == '__main__':
    main()
