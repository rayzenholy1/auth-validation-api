# Валідація та обробка помилок

[Атрибути DTO](AuthApi/Accounts.cs) перевіряють дані запиту. [UseExceptionHandler](AuthApi/Program.cs) повертає ProblemDetails з traceId. Тести охоплюють невірні дані, повторну реєстрацію та помилку входу.

[Основний код](AuthApi/Errors.cs) · [Запуск](AuthApi/README.md) · [Тести](AuthApi.Tests)

Потрібен .NET 8 SDK.

```powershell
dotnet test
```
