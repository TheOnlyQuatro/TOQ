# NetCheck: notes for Claude

NetCheck is a small offline Windows 10 app. It tells people who aren't technical
why their network isn't working (a loose cable, for example) and what to try, so
they don't need to call the help desk. README.md explains how it is used.

The network is closed, sometimes reached over a VPN, so the app must never contact
the internet. It only tests the server set in `Check.Server`, if any.

The target PCs run 64-bit Windows 10 LTSC and Windows 11 LTSC. The window is in
Lithuanian. The owner will fill in the help desk contact (`Window.HelpDesk`).

## Where things stand (2026-12-22)

Done:
- Lithuanian window text. Internet checks replaced by the optional server check.
- Tested in a 64-bit Windows 10 Pro 22H2 virtual machine: `build.cmd` works, all
  118 tests pass, and the app gave the right answer when everything worked, with
  the cable unplugged, adapter disabled, wrong router, no address, and the server
  answering, not answering and not found by name.
- Memory there: about 11 MB in Task Manager after opening, levelling off at 17 to
  18 MB after 130 checks. A check takes under a second, or about 7 seconds when
  the router doesn't answer.

Never tested:
- Any LTSC edition, Windows 11, or a Lithuanian Windows.
- Real Wi-Fi, a real VPN, or a real old PC.

## Next

1. Test on Windows 11 LTSC and Windows 10 LTSC.
2. The owner proofreads the Lithuanian and fills in `Window.HelpDesk` and
   `Check.Server` in `messages.txt`.

## How to work on this

- Ask before installing anything or changing system settings.
- Explain in simple words, one step at a time, with the exact text to type and
  where to type it. Say so when a step needs the admin password.

## Rules for the code

- C# 5 syntax only. `build.cmd` uses the old compiler that comes with Windows,
  so no `?.`, `$"..."` or `nameof`.
- No extra packages and no installer. It has to stay one small file.
- The app only looks at the PC. It must never change a setting.
- Every sentence the user sees lives in `src/Texts.cs` and must also be in
  `messages.example.txt`, with the same wording. A test checks this.
- `src/Texts.cs` must stay UTF-8 with a BOM, or the Lithuanian letters break.
- Rules for deciding what is wrong go in `src/Diagnosis.cs`, which has no network
  access, so they can be tested.

## Run the tests

On Windows, `build.cmd` runs them. On Linux, with Mono installed:

    mcs -langversion:5 -main:Tests -out:/tmp/Tests.exe -r:System.dll,System.Core.dll,System.Drawing.dll,System.Windows.Forms.dll,System.Management.dll src/*.cs tests/*.cs
    mono /tmp/Tests.exe messages.example.txt
