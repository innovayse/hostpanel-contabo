# Hostpanel Contabo plugin

[Hostpanel](https://github.com/innovayse/hostpanel) |
[Documentation](https://hostpanel.innovayse.com/docs/)

A virtual server plugin for [Hostpanel](https://github.com/innovayse/hostpanel) that runs servers on Contabo. It is owned
and published by Innovayse. It is an external plugin: a separate .NET class library that references only the published
`Hostpanel.Sdk` package and implements `IVirtualServerPlugin`, `IVirtualServerListPlugin` and
`IVirtualServerLocationPlugin` and `IVirtualServerScheduledTerminatePlugin`. It is not part of the host.

- Plugin id: `contabo`, type `Provisioning`, capabilities `virtualServer`, `virtualServerList`,
  `virtualServerLocations` and `virtualServerScheduledTerminate`, server module `contabo`, minimum host version 0.12.0, manifest version 2.
- SDK: `Hostpanel.Sdk` **3.19.0** from nuget.org, pinned in `Directory.Packages.props`.
- Target: `net8.0`.
- License: proprietary, all rights reserved by Innovayse (see `LICENSE`).

> **Tested against a real Contabo account: no.** Every test runs against a fake written from the Contabo API
> documentation (`https://api.contabo.com/api-v1.yaml`). The points under "Assumptions to verify against a real account"
> must be checked before the first release.

## Credentials

Contabo authenticates with OAuth2 (the password grant against `https://auth.contabo.com`) and four values from the
customer control panel (API details page). They go into the fields of the Hostpanel server record, which the host stores
encrypted, never into a plugin setting:

| Server form field | Contabo value |
|---|---|
| Host name | `api.contabo.com` (no other host is accepted), SSL on, port empty or 443 |
| OAuth2 client id (the account id field) | ClientId |
| API token | ClientSecret |
| User name | API User (the e-mail address of the control panel login) |
| Password | API Password |

One server record is one Contabo account. A record that names another host or port, is saved without SSL, or lacks one of
the four values, is treated as not configured and nothing is sent. The access token is cached in memory until 30 seconds
before the lifetime the token endpoint states; a cached token the API refuses is replaced once.

## Settings

| Key | Meaning |
|---|---|
| `region` | The region new servers are created in when the product chooses no location: `EU`, `US-central`, `US-east`, `US-west`, `SIN`, `UK`, `AUS`, `JPN` or `IND`, exactly as written. |
| `period` | The initial contract term of a new server in months: `1`, `12` or `24`. Contabo bills the whole term. Empty means 1. |

## What it does

The provisioning reference of a server is its Contabo instance id. A plan is a Contabo product id (for example `V153`),
an image is a Contabo image id (a UUID).

| Host operation | Contabo API call | Notes |
|---|---|---|
| Create | `GET /v1/compute/instances?displayName=`, `GET /v1/compute/images/{id}`, `GET`/`POST`/`PATCH /v1/secrets`, `POST /v1/compute/instances` | A paid order with the `period` setting. Keyed on the display name the host chose (see Idempotency). The root password and the SSH key are stored as secrets and the order names their ids. The default user is `root`, or `administrator` for a Windows image. Answers the reference and the addresses the instance already has, and no generated password, because Contabo applies the requested one. |
| Start, stop | `POST .../actions/start`, `.../actions/stop` | The state is read first; an instance already in the wanted state is `AlreadyApplied`. Stop is the immediate power off (the graceful `shutdown` is not used: a guest may ignore it). The plugin waits up to 60 seconds for the state; then `Pending`. An instance still being provisioned or installed throws, so the host retries. |
| Restart | `POST .../actions/restart` | A stopped instance is refused (`Other`). |
| Suspend, unsuspend | plugin store, `actions/stop` | Contabo has no suspension. Suspend sets the suspended mark and stops the instance; start, restart, rebuild and password reset are refused with `AccessDenied` while it is set. Unsuspend clears it and does not start the instance. |
| Terminate | `POST .../cancel`, `actions/stop`, `DELETE /v1/secrets/{id}` | **Cancels the contract, does not delete.** See Terminate. A missing instance is `AlreadyApplied`. |
| Rebuild | `PUT /v1/compute/instances/{id}` | Reinstalls from the image with the requested root password (through the secret). Erases the disk. |
| Reset root password | `POST .../actions/resetPassword` | Sets the requested password through the secret. |
| Change plan | none | The API lists upgrade offers (`GET .../products/available`) but documents no call that submits one. The current plan answers `AlreadyApplied`, any other `NotSupported`. |
| Console | none | The API documents a VNC response shape but no endpoint that serves it. `NotSupported`; the capability is not declared. |
| Usage | `GET /v1/compute/instances/{id}` | The power state and the memory and disk of the instance in bytes. Contabo reports no load, use or traffic. |
| Plans | none | The API has no product listing. The plans are the Cloud VPS and VDS products of the table in the create documentation, with their disk sizes. Storage VPS products are left out because the API documentation says Storage VPS are not supported by the API. |
| Images | `GET /v1/compute/images` | Every page; standard and custom images of the account. |
| Locations | `GET /v1/data-centers` | One location per region that has a data centre with the `VPS` or `VDS` capability and that a create accepts. No country code, city or plan list, because the API does not give them in a usable form. A location the host chose replaces the `region` setting for that create; one the listing does not hold is refused with `Other`. |
| List servers | `GET /v1/compute/instances` | Pages of 100; the cursor is the next page number. |
| Test connection | `GET /v1/compute/instances?size=1` | Never throws. Wrong credentials are `AuthenticationFailed`. Contabo reports no version. |

## Terminate

Contabo instances are contracts with a term of 1, 12 or 24 months. The API has no call that deletes an instance; the only
way to end it is `POST /v1/compute/instances/{id}/cancel`, which sets a `cancelDate`. Contabo keeps the instance, and keeps
billing it, until that date, and removes it then. `TerminateOrScheduleServerAsync` therefore:

1. reads the instance (a missing one is `AlreadyApplied` with no date);
2. stops the instance if it runs, so the client loses the service now;
3. answers `AlreadyApplied` with the instance's `cancelDate` when it already has one, and sends no second cancellation;
4. otherwise sends the cancellation, without a date, so it takes effect at the earliest date Contabo allows, and answers
   `Succeeded` with the `cancelDate` of the answer;
5. deletes the secrets the plugin stored for the service.

The date is read as the start of that day in UTC. The plain `TerminateServerAsync`, which an older host calls, runs the
same steps and answers `Succeeded` or `AlreadyApplied` without the date.

## Idempotency and failing safely

- A create looks up the display name first and keeps only instances whose name is exactly the host's name. An instance
  found is the earlier attempt and is answered `AlreadyApplied` with its reference; nothing is ordered again. This covers
  a retry after a lost answer or a timeout. Two first attempts that run at the very same moment could both find nothing
  and order twice: Contabo does not refuse a repeated display name, and its API offers no idempotency key.
- `x-request-id` is a fresh UUID on every request. Contabo requires it and documents it only as an identifier for support
  cases, so it cannot stop a repeated order and is not used as if it could.
- Start, stop, suspend and unsuspend read the state first and are safe to repeat.
- Any answer that is not a clear refusal (429, 5xx, a 4xx other than the ones below, a redirect, an answer that is not
  Contabo's JSON, larger than 4 MiB or slower than 30 seconds, a platform that cannot be reached) is thrown as a
  `ContaboApiException`, so the host retries and the service stays pending; it is never reported active.
- Clear refusals are `404`, `401`, `403`, `402` and `400`, each only when the error body repeats the status in
  `statusCode`. The `message` text is never read. A `402` on an order ("requires additional payed service") is refused
  with `Other`: Contabo documents no distinct code for a quota or a capacity refusal, so the plugin does not claim
  `LimitReached`. A `400` on storing a password is `PasswordRejected` (Contabo's password policy).

## Security

- The four credentials are stored by the host in the encrypted fields of the server record and are sent only in the form
  of the token request to `auth.contabo.com`. The token is sent only in the authorization header to `api.contabo.com`.
- No credential, token, root password or SSH key appears in a log line, an exception message, a result or an address.
- The root password and the SSH key are stored in the account's Contabo secrets store, because the API accepts them only
  as secret ids. Anyone with API access to the same Contabo account can read them there. They are deleted on terminate.

## Assumptions to verify against a real account

- The token endpoint answers `access_token` and `expires_in` (standard OAuth2); without `expires_in` the token is used for
  one call only. Wrong credentials answer 400 or 401 with an OAuth2 `error` member.
- Error answers carry `statusCode` equal to the HTTP status (the documentation shows this shape for one error only).
- `displayName` and `name` filters may match partially; the plugin filters exactly afterwards.
- `ramMb` and `diskMb` are binary megabytes, and the disk sizes of the product table are binary gigabytes.
- An instance appears in `GET /v1/compute/instances` as soon as the order is answered, so a retry finds it.
- Cancelling without a `cancelDate` ends the contract at the earliest date allowed, and a second cancel is never needed.
- `resetPassword` and a reinstall apply the root password from the secret on Linux and Windows images.
- Contabo may read the secret while the installation runs after the order; that is why the secrets are kept until
  terminate instead of being deleted right after the call.
- Secret ids and instance ids are whole numbers in JSON.

## Development

```bash
dotnet build -p:NuGetAudit=false
dotnet test --no-build
```

Read `rules/` before changing anything. Releases are described in `rules/plugin.md`.

## Brand assets

The Contabo name and logo belong to their owner and are used here only to identify the integration. The logo and the
square app icon are the files the vendor serves from its own website https://contabo.com/, taken unaltered:

- https://cdn.contabo.com/contabo-logo-2.svg (the logo, shown unaltered in the pictures)
- https://cdn.contabo.com/android-chrome-512x512.png (the square app icon, kept unaltered as `assets/icon.png`)

- `src/Innovayse.Hostpanel.Plugins.Contabo/assets/icon.png` is the official square app icon.
- The cover and the screenshots in `screenshots/` are mock-ups of this plugin's own Hostpanel screens, drawn in the
  editable SVG sources in `design/` and rendered to 1600 by 1000 WebP. They show the official logo in the header and are
  not copies of the vendor's site.

