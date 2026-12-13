# Changelog
All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](http://keepachangelog.com/en/1.0.0/)
and this project adheres to [Semantic Versioning](http://semver.org/spec/v2.0.0.html).

## SKC 埋め込み版（2026-12-14）

- release/1.2（8e3a10554637）を Packages/ に取り込んだ。
- Unity 6.7 の API Updater が書き換えた内容（`Localization.Tr` → `L10n.Tr`、`LocalizationAttribute` の移動）をそのまま含む。
  git 参照のままだと、新しいクローンや CI では書き換え前のソースが取得され、CS0619 などでコンパイルできない。

## [1.1.0] - 2019-10-31
*This is the first version of UnityChan Spring Bone in the package form.*

### Changed
- Directory Structure changed in package form.

### Fixed

## [1.0.0] - 2018-05-09
- Initinal Release
