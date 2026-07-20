# API Versioning Policy

Our team ensures API stability through strict contract discipline. This policy defines how we preserve backwards compatibility and sunset legacy versions.

## 1. What Counts as a Breaking Change
Any change that would cause a downstream client (e.g., our Angular application or partner integrations) to fail is classified as breaking. This includes:
* Removing fields or objects from JSON responses.
* Renaming JSON fields.
* Changing response HTTP status codes.
* Adding new mandatory query or body parameters.
* Tightening validation rules.
* Modifying default sorting orders.

## 2. What Counts as Additive (Non-Breaking)
These changes are additive and safe to publish without a new major version:
* Adding new, optional fields to JSON responses.
* Introducing new endpoints.
* Adding optional query parameters with default fallbacks.

## 3. Sunset Policy
When a new major version of the API is launched:
* The previous version is marked as **Deprecated** immediately.
* We commit to maintaining the deprecated version for a minimum **6-month sunset window** to allow clients adequate time to migrate.

## 4. Communication Strategy
* **Headers:** Every deprecated response contains `Deprecation: true`, a `Sunset` date (RFC 7231 format), and a `Link` header indicating the successor URL.
* **Changelog:** A clear summary of modifications accompanies every new release.
* **Notifications:** Registered API consumers will receive an automated migration warning email at the start of the sunset window.

## 5. Skipping Versions
Clients are permitted to skip minor or immediate versions (e.g., migrating directly from V1 to V3) without being forced to deploy intermediate states.