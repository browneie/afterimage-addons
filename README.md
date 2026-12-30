# Afterimage add-ons

Extras for Afterimage, the instant replay app for Mac and Windows. Afterimage stays small, and you add only what you want.

## Get one

In Afterimage, open **Settings → Add-ons** and click **Install**. Its button shows up right away, and is gone again when you click **Remove**. You don't need to download anything from this page. Afterimage tells you when there's a newer version.

| Add-on | What it does | Mac | Windows |
|---|---|---|---|
| Save as MP3 | Adds MP3 to **Save as** in Trim | ✓ | ✓ |
| Save as GIF | Adds GIF to **Save as** in Trim, for up to 20 seconds | ✓ | ✓ |
| 4K upscaler | Adds 4K to **Save as** in Trim: enlarges a clip with sharp pixels, so it looks better on YouTube | ✓ | ✓ |
| Clip converter | Adds H.264, HEVC and, on Windows, AV1 to **Save as** in Trim | ✓ | ✓ |
| OBS game capture | Records a game directly, also in exclusive fullscreen. Uses OBS Studio, which Afterimage can install for you | | ✓ |
| Keys and clicks | Records the keys and clicks you pick, so Trim can draw them on a clip | ✓ | ✓ |
| Phone access | Watch and download clips on a phone on the same Wi-Fi | ✓ | ✓ |
| Session recap | When a game closes, offers its new clips to keep or delete | ✓ | ✓ |
| f0e blur | Motion blur for clips. Made by [f0e](https://github.com/f0e/blur), downloaded from there | ✓ (Apple silicon) | ✓ |

The converter, the upscaler, OBS game capture, keys and clicks, phone access and session recap work inside Afterimage, so their code isn't here. Installing one here makes it appear and turns it on.

## Are they safe?

An add-on is a program. It can do anything on your computer that Afterimage can, like any app you install. So:

- The code of every add-on that's a program of its own is here, where anyone can read it. f0e blur's is in [its own repository](https://github.com/f0e/blur).
- Every change is read by the owner of this repository before it's added. Nothing reaches Afterimage before that.
- The downloads are built from that code by GitHub, or by the owner when GitHub can't. Nobody else can upload one.
- Afterimage only downloads add-ons from this repository's `downloads` folder, and checks that each file is exactly the one on the list.

Found something wrong? Open an issue.

## Make your own

You write a small program, and add it here with a pull request. **[How to make an add-on](CONTRIBUTING.md)** has every step, with an example you can copy.

## Licence

MIT, see [LICENSE](LICENSE). f0e blur has its own licence.
