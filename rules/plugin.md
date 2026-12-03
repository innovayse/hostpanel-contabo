# The plugin

> **Required:** every member documented, every block braced, every change tested.
> [documentation.md](documentation.md) · [code-style.md](code-style.md) · [testing.md](testing.md)

This repository holds one Hostpanel provisioning plugin for Contabo virtual servers, published by Innovayse. The plugin
contract is the `Hostpanel.Sdk` NuGet package, pinned to one released version in `Directory.Packages.props`. Move the pin
deliberately, with a `CHANGELOG.md` entry.

## Layout

```
src/Innovayse.Hostpanel.Plugins.Contabo/
  plugin.json                  the manifest the host reads
  Domain/                      pure rules and value types: references, names, plans, regions, periods, status words, error classification, results
    Enums/                     the enums, with explicit values
    Exceptions/                the one exception for an answer that leaves the outcome unknown
  Application/                 the entry point (ContaboProvisioningProvider) and the behaviour it orchestrates
    Interfaces/                ports: the calls the plugin makes to the platform (IContaboApi) and the marks (IContaboMarks)
  Infrastructure/              everything that touches the outside world
    Configuration/             the endpoint and credentials, paths, query names, headers, operation labels and read limits
    Dtos/                      the platform's JSON shapes (the Wire records), mapped to Domain types before they leave
    Storage/                   the suspended mark of an instance in the host's plugin store
tests/Innovayse.Hostpanel.Plugins.Contabo.Tests/   mirrors src/, plus Architecture/ and Support/
```

Dependencies point inward only: Infrastructure may use Application and Domain, Application may use Domain, Domain uses
nothing of ours. The entry point is the one Application class allowed to build the Infrastructure client, because the host
creates the plugin and the plugin has to compose itself. `Architecture/LayerDependencyTests` enforces this.

## The manifest (`plugin.json`)

- `id` is `contabo`, never changed after release.
- `author` is `Innovayse`. `type` is `Provisioning`. `capabilities` lists `virtualServer`, `virtualServerList`,
  `virtualServerLocations` and `virtualServerScheduledTerminate`, the interfaces the provider implements; console, snapshots, backups and firewall are not
  declared (a regression test says so). `minHostVersion` is 0.12.0, the first host that knows the SDK 3.19.0 contract.
  `serverModules` lists `contabo`. `serverAccountIdLabel` turns on the account id field of the server form, which holds
  the OAuth2 client id.
- `entryPoint` is the full name of the provider class and must be updated if the class moves.
- `version` equals `<Version>` in the project file and the release tag, without the `v`.

## What a plugin may and may not do

- **Never carry the host's assemblies.** The SDK is referenced with `ExcludeAssets="runtime"`: the host already loads it.
- **Reach the platform only through `IPanelTransport`.** The plugin never creates its own `HttpClient`.
- **The credentials go only to Contabo's own hosts**, `api.contabo.com` and `auth.contabo.com`, on 443. A server record
  that names another host or port, or is saved without SSL, gets no endpoint. The four credentials are written only into
  the form of the token request; the bearer token only into the authorization header. An answer that finally came from
  another address, and a redirect, are thrown.
- **Credentials live in the server record**, whose secret fields the host stores encrypted: client id in `AccountId`, client
  secret in `ApiToken`, API user in `Username`, API password in `Password`. No credential is a plugin setting.
- **Tokens are cached in memory only**, keyed by a SHA-256 hash of the credentials, until 30 seconds before the lifetime the
  token endpoint states. A cached token the API refuses with 401 is dropped and the call repeated once with a new token.
- **Every API request carries a fresh `x-request-id`**, a version 4 UUID, as the API requires. It is not an idempotency
  key: Contabo documents it for support only.
- **A transport fault is wrapped, never passed on.** Every unknown outcome is a `ContaboApiException` with a kind
  (`RateLimited`, `ServerError`, `Unreachable`, `TimedOut`, `Unsettled`, `Unexpected`) and no inner exception, and
  Application catches that type only.
- **A refusal is decided from the HTTP status and the `statusCode` member of the error body only**, never from `message`.
- **JSON is read exactly**: plain `JsonSerializerOptions`, member names in their own case, numbers from numbers only.
- **Time is the injected `TimeProvider`**: the deadline of a call, the token lifetime, the wait for a power change.
- **Never log or report a credential, a token, a root password or an SSH key, and never put one in an address.**
- **Root passwords and SSH keys go through the Contabo secrets store**, because the API accepts only secret ids. They are
  stored under `hostpanel-service-<service id>-root-password` and `-ssh-key`, written again on every create, rebuild and
  reset, and deleted on terminate.
- **A create is keyed on the display name** the host chose: the plugin looks the name up first (exact match only) and an
  instance that holds it is the earlier attempt, answered `AlreadyApplied` without a second paid order.
- **Terminate stops the instance and cancels the contract**; it does not delete. Contabo has no immediate delete in its
  API; the instance stays, and is billed, until its `cancelDate`. `TerminateOrScheduleServerAsync` answers that date
  (`Succeeded` now, `AlreadyApplied` on a repeat), and the plain `TerminateServerAsync` shares its logic without the date.
- **A vendor word is read by its exact name** (a `switch` on constants), never with `Enum.TryParse`.
- **No external product names, internal system names or real server data** in code, comments, fixtures or documentation.

## Signing and release

An uploaded package carries a detached Ed25519 signature, `plugin.sig`, at its root, made by the release workflow in the
protected `release` environment. The private key never enters this repository.

1. Bump `<Version>` in the project file, `version` in `plugin.json`, and add a `CHANGELOG.md` section headed `## [X.Y.Z]`
   with at least 10 characters of notes.
2. Merge to `main`; `ci.yml` must be green.
3. Push the tag `vX.Y.Z`. `release.yml` verifies the versions, builds and tests, then stops at the `release` environment,
   signs the package and uploads it to the plugin marketplace.
