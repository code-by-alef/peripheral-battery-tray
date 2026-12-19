# Contributing
Branch from main and open a focused pull request. Run ./build.ps1 on x64 Windows with Framework 4.8+. Do not attach local logs or hardware identifiers.

For each new device include model, manufacturer, type, exact VID/PID and collection, protocol revision, connection, public source commit and license, firmware, Windows build and validation date. Provide sanitized fixtures for success, wrong interface, invalid data, cancellation and timeout. No speculative commands. Label simulations and hardware results separately.

Only maintainers publish versioned previews. Match assembly, installer and tag versions. Verify the draft checksums before publishing. Reserve 1.0 for hardware acceptance.
