# GeoTrack

An iPhone location app written in C# with .NET MAUI 10. It uses Apple Maps, so no API key is needed. Places and trips are stored only on the phone; addresses are looked up through Apple.

## Get it on your iPhone without a Mac

You need a free GitHub account, a Windows PC, your iPhone and a USB cable.

### 1. Build it on GitHub's Mac

1. Create a new repository on github.com. Public builds are free; private ones use your monthly allowance, which Mac builds use up quickly.
2. Choose "uploading an existing file" and drag in everything from this folder, including `.github`. Commit to the `main` branch.
3. Open the Actions tab. "Build iPhone app" starts by itself.
4. When it turns green, open the run and download `GeoTrack-iPhone`. Unzip it to get `GeoTrack.ipa`.

If it turns red, open the failed step and copy the error.

### 2. Install it from Windows

1. Install Sideloadly from sideloadly.io, plus the iTunes and iCloud versions it asks for (from Apple's website, not the Microsoft Store).
2. Connect the iPhone by cable and tap Trust.
3. In Sideloadly choose `GeoTrack.ipa`, enter your Apple ID and press Start. Sideloadly is not made by Apple, so consider a separate Apple ID just for this.
4. On the iPhone: Settings > General > VPN & Device Management > tap your Apple ID > Trust.
5. Turn on Settings > Privacy & Security > Developer Mode and restart when asked.

With a free Apple ID the app stops opening after 7 days. Install it again over the top with the same Apple ID to carry on. Do not delete the app first, because that deletes your places and trips. A paid Apple Developer membership extends this to a year.

## Changing the app

Edit the code and commit; GitHub builds a new version each time.

| Folder in `GeoTrack` | Contents |
|---|---|
| `Core` | Distance maths, trip recording, saving, GPX export |
| `Services` | GPS access and the running trip |
| `Pages` | The Map, Places and Trips screens |
| `Platforms/iOS` | iPhone settings, including the location permission text |

## Good to know

- Trips keep recording with the phone locked. Swiping the app closed stops the recording; what was recorded so far is kept, up to about the last minute.
- Continuous GPS uses noticeable battery.
