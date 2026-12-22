# NetCheck

A small Windows app that tells people, in plain words, why their network isn't
working and what to try. It is meant for simple problems like a loose cable,
before anyone calls the help desk.

- Works with no internet connection.
- Runs only while its window is open. Nothing stays in the background.
- Only looks at the PC. It never changes a setting.
- Uses what Windows 10 already has, so there is nothing to install.

## Build it

On a Windows 10 PC, double-click `build.cmd`. It runs the tests and creates
`NetCheck.exe`. Copy that one file to any PC and open it.

## See every screen without breaking anything

    NetCheck.exe --demo CableUnplugged

Other names: `None`, `NoAdapter`, `AdapterDisabled`, `WifiDisconnected`,
`NoAddress`, `RouterUnreachable`, `NoInternet`, `NamesNotWorking`, `LoginPage`,
`WebBlocked`.

## Change the wording or language

Copy `messages.example.txt` to `messages.txt`, put it next to `NetCheck.exe` and
edit it. For example, give people a number to call:

    Window.HelpDesk = Still stuck? Call the help desk on 1234.

## What it checks

1. Is a cable or Wi-Fi connected?
2. Does the PC have a network address?
3. Does the router answer? (ping, then ARP for firewalls that ignore ping)
4. Do the internet, website names (DNS) and a test web page work?

The internet checks contact `1.1.1.1` and `8.8.8.8` on port 443, and
`www.msftconnecttest.com`, the page Windows uses for its own check. If your
firewall blocks that page, the app will report a problem that isn't there.
