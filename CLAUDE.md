# NetCheck: notes for Claude

NetCheck is a small offline Windows 10 app. It tells people who aren't technical
why their network isn't working (a loose cable, for example) and what to try, so
they don't need to call the help desk. README.md explains how it is used.

## Where things stand (2026-12-22)

Done:
- First version written. All automated tests pass.
- Right answer on 13 simulated networks on Linux (network namespaces, each one
  set up or broken in a different way).
- The window opens and looks right under Wine. Wine lists no network adapters,
  so it can't be used to test the network checks.

Never tested:
- Anything on real Windows, including `build.cmd`.
- Memory use on Windows 10. The target PCs are old, so this matters.
- Spotting an adapter that is disabled in Windows (`AnyAdapterDisabled` in
  `src/Probes.cs`).

## Next: test it in a Windows 10 virtual machine

1. Check the PC's virtualization support, memory and free disk space. Allow
   about 40 to 60 GB for the VM.
2. Suggest a VM setup. On Linux that is probably QEMU/KVM with virt-manager.
3. Install Windows 10 from Microsoft's official download.
4. In the VM, run `build.cmd`, then open `NetCheck.exe`.
5. Set the VM's network link to "down" to imitate an unplugged cable, then click
   Check again. It should say the cable looks unplugged.
6. Set the link back to "up", disable the adapter in Windows and check again. It
   should say the connection is switched off in Windows.
7. Note how much memory `NetCheck.exe` uses in Task Manager.
8. Fix what is wrong and update this file.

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
  `messages.example.txt`. A test checks this.
- Rules for deciding what is wrong go in `src/Diagnosis.cs`, which has no network
  access, so they can be tested.

## Run the tests

On Windows, `build.cmd` runs them. On Linux, with Mono installed:

    mcs -langversion:5 -main:Tests -out:/tmp/Tests.exe -r:System.dll,System.Core.dll,System.Drawing.dll,System.Windows.Forms.dll,System.Management.dll src/*.cs tests/*.cs
    mono /tmp/Tests.exe messages.example.txt
