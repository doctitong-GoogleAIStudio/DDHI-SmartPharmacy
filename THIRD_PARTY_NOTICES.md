# Third-party components
.NET / ASP.NET Core / WPF / EF Core: Microsoft, MIT.
Npgsql / Npgsql EF Core provider: PostgreSQL License.
Serilog: Apache-2.0.
ZXing.Net: Apache-2.0.
xUnit and test SDK: test-only dependencies; see their package licenses.
Inno Setup: Jordan Russell / Martijn Laan, Inno Setup License.
PostgreSQL 17.12 binaries are bundled in the server installer only. See PostgreSQL/server_license.txt for vendor and component notices. Archive SHA256: a2cd8a774389347b70be7748ac4a37ef43cb6ee539c5fc3e85ae264b15e4a04c.
Microsoft System.Security.Cryptography.ProtectedData and System.ServiceProcess.ServiceController: MIT.
Microsoft Visual C++ x64 runtime is a destination-server prerequisite obtained separately from Microsoft; it is not redistributed here.
The authoritative hospital logo is supplied by the user and is not licensed as an open-source asset.
Dependency lock files and the software bill of materials identify exact versions.


## NLM RxNorm online identity service

External medicine-name lookup uses the non-proprietary RxNorm API (https://rxnav.nlm.nih.gov/REST/). It does not use proprietary source vocabularies or RxClass/SNOMED content. NLM identity metadata is cached transiently for 12–24 hours, and requests are serialized with a 100 ms minimum interval. Clinical interaction content is not supplied by this terminology service.

This product uses publicly available data from the U.S. National Library of Medicine (NLM), National Institutes of Health, Department of Health and Human Services; NLM is not responsible for the product and does not endorse or recommend this or any other product.

Terms: https://lhncbc.nlm.nih.gov/RxNav/TermsofService.html
