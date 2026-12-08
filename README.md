# Canducci GeneratePassword

[![Run Unit Tests](https://github.com/fulviocanducci/Canducci.GeneratePassword/actions/workflows/test.yml/badge.svg)](https://github.com/fulviocanducci/Canducci.GeneratePassword/actions/workflows/test.yml)
[![Coverage Status](https://coveralls.io/repos/github/fulviocanducci/Canducci.GeneratePassword/badge.svg?branch=master)](https://coveralls.io/github/fulviocanducci/Canducci.GeneratePassword?branch=master)

A .NET password hashing library with two separate implementations: Argon2id and PBKDF2.

## English

### Argon2id (recommended)

[![](https://img.shields.io/nuget/dt/Canducci.GeneratePassword.Argon2id.svg)](https://www.nuget.org/packages/Canducci.GeneratePassword.Argon2id/)
[![NuGet](https://img.shields.io/nuget/v/Canducci.GeneratePassword.Argon2id.svg?style=plastic&label=version)](https://www.nuget.org/packages/Canducci.GeneratePassword.Argon2id/)

### PBKDF2 (compatibility and specific scenarios)

[![](https://img.shields.io/nuget/dt/Canducci.GeneratePassword.svg)](https://www.nuget.org/packages/Canducci.GeneratePassword/)
[![NuGet](https://img.shields.io/nuget/v/Canducci.GeneratePassword.svg?style=plastic&label=version)](https://www.nuget.org/packages/Canducci.GeneratePassword/)

### NuGet Packages

#### Argon2id

```powershell
PM> Install-Package Canducci.GeneratePassword.Argon2id
PM> Install-Package Canducci.GeneratePassword.Argon2id.Extensions.DependencyInjection
```

#### PBKDF2

```powershell
PM> Install-Package Canducci.GeneratePassword
PM> Install-Package Canducci.GeneratePassword.Extensions.DependencyInjection
```

### Quick Start - Argon2id

#### Without Dependency Injection

```csharp
using Canducci.GeneratePassword.Argon2id;

string password = "abc@#$%12";

IArgon2idConfiguration config = new Argon2idConfiguration();
IArgon2idPasswordHasher hasher = new Argon2idPasswordHasher(config);

// Generate separate salt and hash
IArgon2idValue value = hasher.Hash(password);

// Verify password
bool valid1 = hasher.Valid(password, value);
bool valid2 = hasher.Valid(password, value.Salt, value.Hashed);

// Generate encoded hash
// Format: argon2id-v1$iterations$memoryKb$parallelism$salt$hash
string encoded = hasher.HashEncoded(password);

// Verify encoded hash
bool valid3 = hasher.ValidEncoded(password, encoded);
```

### Verify and NeedsRehash

The library provides two methods to simplify password verification and automatic hash upgrades.

- `Verify`: verifies the password and indicates whether the stored hash needs to be upgraded.
- `NeedsRehash`: checks whether the parameters used to generate the stored hash are outdated compared to the current configuration.

#### Verify

```csharp
PasswordVerificationResult result = hasher.Verify(password, encoded);

if (!result.Verified)
{
    Console.WriteLine("Invalid password.");
    return;
}

if (result.NeedsRehash)
{
    Console.WriteLine("Password hash needs to be upgraded.");
}
```

`PasswordVerificationResult` provides two properties:

| Property | Description |
|---|---|
| `Verified` | Indicates whether the password is valid. |
| `NeedsRehash` | Indicates whether the stored hash needs to be upgraded. |

#### NeedsRehash

You can also check whether a hash needs to be upgraded without verifying the password.

```csharp
bool needsRehash = hasher.NeedsRehash(encoded);

if (needsRehash)
{
    Console.WriteLine("Outdated password hash.");
}
```

### Automatic Hash Upgrade After Login

One of the main advantages of `Verify` is that it allows password hashes to be upgraded progressively, without requiring users to reset their passwords.

```csharp
using Canducci.GeneratePassword.Argon2id;

public async Task<IActionResult> Login(string username, string password)
{
    User user = await repository.GetByUsernameAsync(username);

    if (user == null)
    {
        return Unauthorized();
    }

    PasswordVerificationResult result =
        hasher.Verify(password, user.PasswordHash);

    if (!result.Verified)
    {
        return Unauthorized();
    }

    if (result.NeedsRehash)
    {
        user.PasswordHash = hasher.HashEncoded(password);
        await repository.UpdateAsync(user);
    }

    return Ok();
}
```

The process:

1. The user enters their password.
2. `Verify` checks whether the password is correct.
3. `NeedsRehash` checks whether the stored hash needs an upgrade.
4. If necessary, a new hash is generated using the current configuration.
5. The new hash is saved to the database.

The upgrade happens transparently, without requiring the user to change their password.

### ASP.NET Core with Dependency Injection

```csharp
using Canducci.GeneratePassword.Argon2id;
using Canducci.GeneratePassword.Argon2id.Extensions.DependencyInjection;

public void ConfigureServices(IServiceCollection services)
{
    services.AddArgon2idPasswordHasher(config =>
    {
        // Optional: secure default values are already configured
        config.IterationCount = Argon2idConfiguration.DefaultIterationCount;
        config.MemorySizeKb = Argon2idConfiguration.DefaultMemorySizeKb;
        config.DegreeOfParallelism = Argon2idConfiguration.DefaultDegreeOfParallelism;
    });
}
```

```csharp
using Canducci.GeneratePassword.Argon2id;

public class HomeController
{
    private readonly IArgon2idPasswordHasher _hasher;

    public HomeController(IArgon2idPasswordHasher hasher)
    {
        _hasher = hasher;
    }
}
```

### Quick Start - PBKDF2

```csharp
using Canducci.GeneratePassword;

IPbkdf2Configuration config = new Pbkdf2Configuration();
IPbkdf2PasswordHasher hasher = new Pbkdf2PasswordHasher(config);

IPbkdf2Value value = hasher.Hash("abc@#$%12");

bool valid = hasher.Valid("abc@#$%12", value);
```

### PBKDF2 to Argon2id Migration

Recommended strategy: progressive migration during login, without forcing users to reset their passwords.

Migration flow:

1. Identify the algorithm used by the stored password.
2. If it is Argon2id, verify it using `Verify`.
3. If it is PBKDF2, verify it using the legacy hasher.
4. If PBKDF2 verification succeeds, generate a new Argon2id hash and update the database.
5. Use `Verify` and `NeedsRehash` for subsequent logins.

Example:

```csharp
using Canducci.GeneratePassword;
using Canducci.GeneratePassword.Argon2id;

public bool ValidateAndRehash(
    string password,
    string algorithm,
    string salt,
    string hash,
    Action<string, string, string> updatePassword)
{
    IArgon2idPasswordHasher argon =
        new Argon2idPasswordHasher(new Argon2idConfiguration());

    IPbkdf2PasswordHasher pbkdf2 =
        new Pbkdf2PasswordHasher(new Pbkdf2Configuration());

    if (algorithm == "argon2id")
    {
        return argon.Valid(password, salt, hash);
    }

    if (algorithm == "pbkdf2")
    {
        bool validLegacy = pbkdf2.Valid(password, salt, hash);

        if (!validLegacy)
        {
            return false;
        }

        // Automatically migrate to Argon2id after successful login
        string encoded = argon.HashEncoded(password);

        updatePassword("argon2id", null, encoded);

        return true;
    }

    return false;
}
```

### Legacy Compatibility

`BCrypt`, `BCryptConfiguration`, `BCryptValue`, and `AddGeneratePassword` remain available for backward compatibility and are marked as `Obsolete`.

---

## Português

Biblioteca .NET para hash de senhas com duas implementações separadas: Argon2id e PBKDF2.

### Argon2id (padrão recomendado)

[![](https://img.shields.io/nuget/dt/Canducci.GeneratePassword.Argon2id.svg)](https://www.nuget.org/packages/Canducci.GeneratePassword.Argon2id/)
[![NuGet](https://img.shields.io/nuget/v/Canducci.GeneratePassword.Argon2id.svg?style=plastic&label=version)](https://www.nuget.org/packages/Canducci.GeneratePassword.Argon2id/)

### PBKDF2 (compatibilidade e cenários específicos)

[![](https://img.shields.io/nuget/dt/Canducci.GeneratePassword.svg)](https://www.nuget.org/packages/Canducci.GeneratePassword/)
[![NuGet](https://img.shields.io/nuget/v/Canducci.GeneratePassword.svg?style=plastic&label=version)](https://www.nuget.org/packages/Canducci.GeneratePassword/)

### Pacotes NuGet

#### Argon2id

```powershell
PM> Install-Package Canducci.GeneratePassword.Argon2id
PM> Install-Package Canducci.GeneratePassword.Argon2id.Extensions.DependencyInjection
```

#### PBKDF2

```powershell
PM> Install-Package Canducci.GeneratePassword
PM> Install-Package Canducci.GeneratePassword.Extensions.DependencyInjection
```

### Uso rápido - Argon2id

#### Biblioteca sem injeção de dependência

```csharp
using Canducci.GeneratePassword.Argon2id;

string password = "abc@#$%12";

IArgon2idConfiguration config = new Argon2idConfiguration();
IArgon2idPasswordHasher hasher = new Argon2idPasswordHasher(config);

// Gera salt e hash separados
IArgon2idValue value = hasher.Hash(password);

// Valida a senha
bool valid1 = hasher.Valid(password, value);
bool valid2 = hasher.Valid(password, value.Salt, value.Hashed);

// Gera hash codificado
// Formato: argon2id-v1$iterations$memoryKb$parallelism$salt$hash
string encoded = hasher.HashEncoded(password);

// Valida hash codificado
bool valid3 = hasher.ValidEncoded(password, encoded);
```

### Verify e NeedsRehash

A biblioteca disponibiliza dois métodos para facilitar a validação de senhas e a atualização dos hashes.

- `Verify`: valida a senha e informa se o hash armazenado precisa ser atualizado.
- `NeedsRehash`: verifica se os parâmetros utilizados para gerar o hash estão desatualizados em relação à configuração atual.

#### Verify

```csharp
PasswordVerificationResult result = hasher.Verify(password, encoded);

if (!result.Verified)
{
    Console.WriteLine("Senha inválida.");
    return;
}

if (result.NeedsRehash)
{
    Console.WriteLine("O hash da senha precisa ser atualizado.");
}
```

`PasswordVerificationResult` disponibiliza duas propriedades:

| Propriedade | Descrição |
|---|---|
| `Verified` | Informa se a senha é válida. |
| `NeedsRehash` | Informa se o hash armazenado precisa ser atualizado. |

#### NeedsRehash

Também é possível verificar se um hash precisa ser atualizado sem validar a senha.

```csharp
bool needsRehash = hasher.NeedsRehash(encoded);

if (needsRehash)
{
    Console.WriteLine("Hash de senha desatualizado.");
}
```

### Atualização automática do hash após o login

Uma das principais vantagens do `Verify` é permitir atualizar os hashes progressivamente, sem exigir que os usuários redefinam suas senhas.

```csharp
using Canducci.GeneratePassword.Argon2id;

public async Task<IActionResult> Login(string username, string password)
{
    User user = await repository.GetByUsernameAsync(username);

    if (user == null)
    {
        return Unauthorized();
    }

    PasswordVerificationResult result =
        hasher.Verify(password, user.PasswordHash);

    if (!result.Verified)
    {
        return Unauthorized();
    }

    if (result.NeedsRehash)
    {
        user.PasswordHash = hasher.HashEncoded(password);
        await repository.UpdateAsync(user);
    }

    return Ok();
}
```

O processo:

1. O usuário informa sua senha.
2. `Verify` verifica se a senha está correta.
3. `NeedsRehash` verifica se o hash precisa ser atualizado.
4. Se necessário, um novo hash é gerado utilizando a configuração atual.
5. O novo hash é armazenado no banco de dados.

A atualização acontece de forma transparente, sem exigir que o usuário altere sua senha.

### ASP.NET Core com DI

```csharp
using Canducci.GeneratePassword.Argon2id;
using Canducci.GeneratePassword.Argon2id.Extensions.DependencyInjection;

public void ConfigureServices(IServiceCollection services)
{
    services.AddArgon2idPasswordHasher(config =>
    {
        // Opcionais: os valores padrão seguros já são aplicados
        config.IterationCount = Argon2idConfiguration.DefaultIterationCount;
        config.MemorySizeKb = Argon2idConfiguration.DefaultMemorySizeKb;
        config.DegreeOfParallelism = Argon2idConfiguration.DefaultDegreeOfParallelism;
    });
}
```

```csharp
using Canducci.GeneratePassword.Argon2id;

public class HomeController
{
    private readonly IArgon2idPasswordHasher _hasher;

    public HomeController(IArgon2idPasswordHasher hasher)
    {
        _hasher = hasher;
    }
}
```

### Uso rápido - PBKDF2

```csharp
using Canducci.GeneratePassword;

IPbkdf2Configuration config = new Pbkdf2Configuration();
IPbkdf2PasswordHasher hasher = new Pbkdf2PasswordHasher(config);

IPbkdf2Value value = hasher.Hash("abc@#$%12");

bool valid = hasher.Valid("abc@#$%12", value);
```

### Migração PBKDF2 para Argon2id

Estratégia recomendada: migração progressiva durante o login, sem exigir redefinição de senha em massa.

Fluxo:

1. Identifique o algoritmo utilizado na senha armazenada.
2. Se for Argon2id, valide utilizando `Verify`.
3. Se for PBKDF2, valide utilizando o hasher legado.
4. Se PBKDF2 validar, gere um novo hash Argon2id e atualize o banco.
5. Nas próximas autenticações, utilize `Verify` e `NeedsRehash`.

Exemplo:

```csharp
using Canducci.GeneratePassword;
using Canducci.GeneratePassword.Argon2id;

public bool ValidateAndRehash(
    string password,
    string algorithm,
    string salt,
    string hash,
    Action<string, string, string> updatePassword)
{
    IArgon2idPasswordHasher argon =
        new Argon2idPasswordHasher(new Argon2idConfiguration());

    IPbkdf2PasswordHasher pbkdf2 =
        new Pbkdf2PasswordHasher(new Pbkdf2Configuration());

    if (algorithm == "argon2id")
    {
        return argon.Valid(password, salt, hash);
    }

    if (algorithm == "pbkdf2")
    {
        bool validLegacy = pbkdf2.Valid(password, salt, hash);

        if (!validLegacy)
        {
            return false;
        }

        // Migração automática para Argon2id após login válido
        string encoded = argon.HashEncoded(password);

        updatePassword("argon2id", null, encoded);

        return true;
    }

    return false;
}
```

### Compatibilidade legada

`BCrypt`, `BCryptConfiguration`, `BCryptValue` e `AddGeneratePassword` continuam disponíveis somente para compatibilidade e estão marcados como `Obsolete`.