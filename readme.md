I want to create document retrieval RAG system.
the stack i will use is:
backend: .NET 10 ASP.NET
frontend: angular 21
databse: MS SQL Server 22

setup a clean architecture project and follow SOLID principles. the project structure:
Domain
Domain Shared
Application
Application Contracts
Infrastructure
EFCore
Authentication
Angular

for Auth: use openiddict

generate project solution. create connection string with local mssqldb

I will use spec driven development in this project. 
I want to use plan mode for any feature  creation. create proper plan mode workflow. create docs folder for storing each feature folder.
create detailed .md file for each feature.

when feature creation/ update takes place load only feature docs. dont explore all codebase.
for new feature creation create skill /feature-new which will load the plan workflow.

in plan mode, ask me questions for clarifications and architectural decisions. incorporate answers in plan and present me the final plan. dont start coding till i approve the plan.

after plan inplementation, archive the plan in plan-archive folder.