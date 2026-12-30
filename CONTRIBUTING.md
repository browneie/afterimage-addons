# How to make an add-on

An add-on is a small program. Afterimage starts it, gives it a clip, and it makes a new file. You can make one for Mac, for Windows, or both.

1. [Copy this repository](#1-copy-this-repository)
2. [Describe your add-on](#2-describe-your-add-on)
3. [Write the program](#3-write-the-program)
4. [Try it in Afterimage](#4-try-it-in-afterimage)
5. [Open a pull request](#5-open-a-pull-request)

The steps below make **Save as WAV**, a button that saves a clip's sound without squeezing it.

## 1. Copy this repository

Click **Fork** at the top of the [repository's page](https://github.com/browneie/afterimage-addons), then download your copy with `git clone`.

You need Python 3, and:
- for Mac: a Mac with Xcode's command line tools (`xcode-select --install`)
- for Windows: the [.NET 10 SDK](https://dotnet.microsoft.com/download) (it can build on a Mac too)

## 2. Describe your add-on

Make a folder in `addons` with your add-on's id as its name, and put an `addon.json` in it. This is `addons/wav/addon.json`:

```json
{
  "id": "wav",
  "name": "Save as WAV",
  "version": "1.0.0",
  "author": "your GitHub name",
  "description": "A button that saves a clip's sound as a WAV.",
  "place": "clip",
  "button": "Save as WAV",
  "icon": "music",
  "input": "sound",
  "extension": "wav"
}
```

| Field | What it is |
|---|---|
| `id` | The folder's name: small letters, numbers and dashes. It can't change later |
| `name` | What it's called in Settings, up to 30 letters |
| `version` | Three numbers, like `1.0.0` |
| `author` | You |
| `description` | One sentence, up to 120 letters |
| `place` | `"clip"`: a button on every clip, which uses the whole clip. `"trim"`: a choice under **Save as** in Trim, which uses the part that was picked |
| `button` | What the button says, up to 20 letters |
| `input` | What your program gets: `"sound"`, `"frames"` or `"clip"`, see below |
| `extension` | The new file's, like `"wav"` |
| `icon` | Can be left out: `"music"`, `"picture"`, `"film"`, `"text"` or `"share"` |
| `maxSeconds` | Can be left out: the longest part it can handle |
| `width`, `fps` | Only for `"frames"`, can be left out: how wide the pictures are (at most the clip's own width) and how many there are per second (30) |
| `copy` | Can be left out: `true` also copies the new file, ready to paste |

## 3. Write the program

Afterimage starts your program with everything it needs:

| `input` | Your program is started with | And reads from its standard input |
|---|---|---|
| `"sound"` | `--rate 48000 --channels 2 --output <file>` | The clip's sound: 32-bit floats from -1 to 1, one per channel in turn. `--channels` can be 1 |
| `"frames"` | `--width 480 --height 270 --fps 30 --count 90 --output <file>` | `count` pictures, one after another. Each is `width × height × 4` bytes, from the top left: blue, green, red, and one to ignore |
| `"clip"` | `--clip <the clip> --start 1.5 --end 4 --output <file>` | Nothing. Open the clip yourself, and only use the seconds from `start` to `end` |

The rules:

- **Write the new file to `--output`.** Afterimage gives it its name and puts it next to the clip.
- **Never change the clip.**
- **If it works, end with exit code 0.** If it doesn't, print one clear sentence to standard error and end with 1. Afterimage shows that sentence.
- With `"clip"`, print `progress 0.5` on a line of its own when you're halfway, and so on. For the others, Afterimage can see how far you are.
- No windows, and nothing left running afterwards.

### Mac

Put your Swift files in `addons/<id>/mac`. This is `addons/wav/mac/main.swift`:

```swift
import Foundation

func value(_ name: String) -> String {
    guard let i = CommandLine.arguments.firstIndex(of: "--" + name), i + 1 < CommandLine.arguments.count else {
        FileHandle.standardError.write(Data("--\(name) is missing.\n".utf8))
        exit(1)
    }
    return CommandLine.arguments[i + 1]
}

let rate = UInt32(value("rate"))!, channels = UInt32(value("channels"))!
let sound = FileHandle.standardInput.readDataToEndOfFile()

var file = Data()
func number(_ n: UInt32, bytes: Int) { for i in 0..<bytes { file.append(UInt8(n >> (8 * UInt32(i)) & 255)) } }
file += Data("RIFF".utf8); number(UInt32(36 + sound.count), bytes: 4)
file += Data("WAVEfmt ".utf8); number(16, bytes: 4)
number(3, bytes: 2) // floats
number(channels, bytes: 2); number(rate, bytes: 4); number(rate * channels * 4, bytes: 4); number(channels * 4, bytes: 2); number(32, bytes: 2)
file += Data("data".utf8); number(UInt32(sound.count), bytes: 4)
file += sound

do { try file.write(to: URL(fileURLWithPath: value("output"))) } catch {
    FileHandle.standardError.write(Data("Couldn't save the WAV: \(error.localizedDescription)\n".utf8))
    exit(1)
}
```

### Windows

Put your C# files in `addons/<id>/windows`, and copy `addons/mp3/windows/Addon.csproj` next to them. This is `addons/wav/windows/Program.cs`:

```csharp
string Value(string name)
{
    int i = Array.IndexOf(args, "--" + name);
    return i >= 0 && i + 1 < args.Length ? args[i + 1] : throw new ArgumentException($"--{name} is missing.");
}

try
{
    int rate = int.Parse(Value("rate")), channels = int.Parse(Value("channels"));
    using var sound = new MemoryStream();
    Console.OpenStandardInput().CopyTo(sound);

    using var file = new BinaryWriter(File.Create(Value("output")));
    file.Write("RIFF"u8); file.Write(36 + (int)sound.Length);
    file.Write("WAVEfmt "u8); file.Write(16);
    file.Write((short)3); // floats
    file.Write((short)channels); file.Write(rate); file.Write(rate * channels * 4); file.Write((short)(channels * 4)); file.Write((short)32);
    file.Write("data"u8); file.Write((int)sound.Length);
    file.Write(sound.ToArray());
    return 0;
}
catch (Exception e)
{
    Console.Error.WriteLine("Couldn't save the WAV: " + e.Message);
    return 1;
}
```

Your program runs with the .NET that's inside Afterimage, so it stays tiny and nobody has to install anything.

## 4. Try it in Afterimage

```
python3 build.py check
python3 build.py mac wav
python3 build.py windows wav
```

`check` tells you if something in `addon.json` isn't right. The other two make a folder, `build/mac/wav` or `build/windows/wav`. Copy the `wav` folder to where Afterimage keeps its add-ons:

- Mac: `~/Library/Application Support/Rewind/addons`
- Windows: `%LOCALAPPDATA%\Rewind\addons`

Quit Afterimage and open it again. Your button is there. Try a short clip, a long one, and one without sound.

## 5. Open a pull request

Put your changes on GitHub (`git add addons/wav`, `git commit`, `git push`), open your copy there, and click **Contribute → Open pull request**. Say what the add-on does and what you tried it on.

GitHub checks and builds it by itself. Then all of the code is read before it's added. That goes faster if:

- the pull request has one add-on and changes nothing outside its folder. `downloads` and `afterimage.json` are filled in after the merge
- the code is short and easy to read
- there are no finished programs or libraries in it (`.exe`, `.dll`, `.dylib`): only code
- it uses no packages, or you say why it needs one
- it doesn't go online, start other programs, or open files other than the clip. If it has to, say why
- it's your own work, or its licence allows sharing it. Everything here is under the [MIT licence](LICENSE)

When it's merged, GitHub builds it, and a few minutes later it's in everyone's **Settings → Add-ons**.

## Change an add-on

Do the same, and raise `version` in its `addon.json`. Without that, nobody gets the change: a version that's out is never replaced.
