### Security

- Pin the JWT stack's transitive `Microsoft.Bcl.Cryptography` dependency to 10.0.16 to address
  the .NET denial-of-service advisory GHSA-jhxf-6qff-p2jg.
- Update the ASP.NET Core, Entity Framework Core and `Microsoft.Extensions` packages to 10.0.16
  to address the ASP.NET Core denial-of-service advisory GHSA-fq9x-gv3c-8fxr and the Identity
  advisory GHSA-47j5-f64q-w7xc; `Scalar.AspNetCore` moves to 3.4.4 with them.
