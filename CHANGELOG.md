# Changelog

All notable changes to this project are recorded here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and versions follow
[Semantic Versioning](https://semver.org/spec/v2.0.0.html). From 1.0.0 on, a breaking change to the public API (tracked
in `PublicAPI.*.txt`) needs a new major version.

## [Unreleased]

## [0.2.0] - 2026-12-25

### Added

- `AdMobKeyFetcher` downloads and reads Google's keys with no cache of its own, so your own `IAdMobKeySource` can keep
  them in a cache shared between servers. `AddAdMobVerification` registers it.

### Fixed

- A key request that a resilience handler refused or timed out (Polly's `ExecutionRejectedException` and its subtypes,
  or a total timeout) now counts as a failed fetch: keys under a day old keep working, else the verdict is
  `KeysUnavailable`. Before, the exception escaped the verifier.
- The registered key source asks `IHttpClientFactory` for a client on each fetch, so it follows handler rotation and DNS
  changes, instead of keeping one client for the life of the process.

## [0.1.0] - 2026-12-24

### Added

- First release of `MasonLab.AdMob.Verification`, targeting .NET 10 and 11.
