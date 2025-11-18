SafeVault Application
This project is a secure Blazor WebAssembly application built with ASP.NET Core API endpoints, implementing modern authentication and data handling practices. It features role-based authorization, secure password management, and comprehensive unit testing.
Features

    Blazor WebAssembly Client: A modern, single-page application experience.
    Secure Authentication: JSON Web Tokens (JWTs) are used for stateless authorization.
    Role-Based Access Control (RBAC): Restricts access to sensitive pages and API endpoints based on user roles (User, Manager, Admin).
    Password Hashing: Passwords are securely hashed using IPasswordHasher (SHA-256 with salting) and never stored in plain text.
    PII Encryption: The ASP.NET Core Data Protection API is used to encrypt sensitive user addresses at rest.
    Entity Framework Core: Used for data access via SQL Server.
    xUnit Testing: Robust unit tests using Moq and FluentAssertions cover all controller logic.

Summary of Technical and Security Enhancements
Area	Vulnerability/Issue Identified	Applied Fix/Solution
Passwords	Stored in plain text	Implemented IPasswordHasher (hashing and salting).
Data Exposure	Full models sent to client	Enforced use of Data Transfer Objects (DTOs).
Authentication	Client not sending tokens (401 errors)	Configured client-side AuthorizationMessageHandler; synchronized JWT middleware on server.
Serialization	JSON exception ($id, $values format)	Configured client HttpClient to use ReferenceHandler.Preserve JSON options.
Data Seeding	EF errors (IDENTITY_INSERT / truncation)	Used sequential SaveChanges() in DataSeeder; increased DB column length for password hashes.
Testing	Cannot mock concrete classes	Made DbContext properties virtual to enable Moq mocks.
