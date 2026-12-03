# Changelog

All notable changes to this plugin are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the plugin follows
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.0.0] - Unreleased

### Added

- Contabo virtual servers for Hostpanel (`IVirtualServerPlugin`, `IVirtualServerListPlugin`, `IVirtualServerLocationPlugin`, `IVirtualServerScheduledTerminatePlugin`) on Hostpanel SDK 3.19.0, minimum Hostpanel 0.12.0.
- OAuth2 password grant with the client id, client secret, API user and API password from the encrypted server record; tokens cached in memory until they expire.
- Create keyed on the display name, so a retried order is never placed twice; root password and SSH key passed as stored secrets.
- Start, stop, restart, suspend and unsuspend; rebuild and root password reset with the requested password.
- Terminate stops the server and cancels the Contabo contract; Contabo removes it at the end of the paid term. `IVirtualServerScheduledTerminatePlugin` (`virtualServerScheduledTerminate`) answers the removal date, and a repeat answers the same date without cancelling again. Needs the next Hostpanel SDK release (the `Unreleased` section after 3.19.0); the SDK package reference is not changed yet.
- The `cancelDate` of the cancel answer is read strictly as the documented date-only `yyyy-MM-dd` (invariant culture) and answered as the start of that day in UTC; a missing, empty, date-time or malformed value is an unexpected answer, never a guessed date.
- Products, images and regions as the catalogue; instance listing, usage (power state, memory and disk) and connection test.
