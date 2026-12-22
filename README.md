# NetCheck

A small Windows app that tells people, in plain words, why their network isn't
working and what to try. It is meant for simple problems like a loose cable,
before anyone calls the help desk.

- Made for closed networks. It never contacts the internet.
- Runs only while its window is open. Nothing stays in the background.
- Only looks at the PC. It never changes a setting.
- Uses what Windows 10 already has, so there is nothing to install.

## Build it

On a Windows 10 PC, double-click `build.cmd`. It runs the tests and creates
`NetCheck.exe`. Copy that one file to any PC and open it.

## See every screen without breaking anything

    NetCheck.exe --demo CableUnplugged

Other names: `None`, `NoAdapter`, `AdapterDisabled`, `WifiDisconnected`,
`NoAddress`, `RouterUnreachable`, `NamesNotWorking`, `ServerUnreachable`.

## Change the wording or language

The window is in Lithuanian. The details copied for the help desk are always in
English.

Copy `messages.example.txt` to `messages.txt`, put it next to `NetCheck.exe` and
edit it. For example, give people a number to call:

    Window.HelpDesk = Vis tiek neveikia? Skambinkite IT pagalbai: 1234.

## Check a server inside your network

Without this, the app checks only the cable, address and router. To also check
that people can reach a server, add its name or number to `messages.txt`:

    Check.Server = files.local:445

The number after `:` is the port. Without one, the app uses 443.

## What it checks

1. Is a cable or Wi-Fi connected?
2. Does the PC have a network address?
3. Does the router answer? (ping, then ARP for firewalls that ignore ping)
4. Does your server answer, and can its name be found (DNS)? Only if you set one.

A network without a router is not treated as a fault. A VPN is not checked by
itself, but a server that is only reachable through it will show up as a problem.
