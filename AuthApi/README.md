# Реєстрація та вхід

З кореня рішення запустіть `dotnet run --project AuthApi --urls http://localhost:5121`. Відкрийте [Swagger](http://localhost:5121/swagger). База SQLite створюється автоматично.

1. Надішліть POST /api/auth/register з тестовими даними нижче.
2. Для POST /api/auth/login залиште тільки email та password.
3. Вставте значення accessToken у вікно Authorize. Перевірте GET /api/auth/me.
4. Передайте refreshToken у POST /api/auth/refresh. Повторний запит зі старим значенням поверне 401.
5. POST /api/auth/revoke відкликає один refreshToken, POST /api/auth/revoke-all відкликає всі поточні сесії цього користувача.

```json
{
  "email": "reader@example.org",
  "userName": "reader_1",
  "age": 18,
  "password": "Example_123",
  "confirmPassword": "Example_123"
}
```

JWT діє одну годину. Ключ створюється під час запуску, тому після перезапуску потрібен новий JWT. Відкликання refreshToken припиняє оновлення сесії. Уже виданий JWT діє до закінчення строку або перезапуску.

Контролер приймає HTTP-запити. TokenService видає токени, а ISessionRepository відокремлює операції зі сховищем від контролера. Реалізація SessionRepository реєструється на час запиту.

Перевірка з кореня рішення — `dotnet test AuthApi.Tests`.
