# Security Policy

Thanks for helping keep Haze Media Downloader and its users safe.

## Supported versions

Only the latest release receives security fixes. Please update to the newest version from the [Microsoft Store](https://apps.microsoft.com/detail/9PGM0RG90D96) or the [latest GitHub release](https://github.com/aryandas079/Haze_Media_Downloader/releases/latest) before reporting.

## Reporting a vulnerability

Please **do not open a public issue** for a security problem.

Report it privately in either of these ways:

1. **GitHub (preferred):** open the [Security tab](https://github.com/aryandas079/Haze_Media_Downloader/security/advisories/new) and choose **Report a vulnerability**.
2. **Email:** dasaryan715@gmail.com, with the subject line `Security: Haze Media Downloader`.

Please include:

- What the issue is and what an attacker could do with it
- The app version and your Windows version
- Steps to reproduce, or a short proof of concept
- Any logs or screenshots that help (remove personal information first)

## What to expect

- I will acknowledge your report within about 7 days.
- I will keep you updated while I investigate and, if the report is confirmed, work on a fix.
- Once a fix is released, I am happy to credit you in the release notes unless you prefer to stay anonymous.

This is a solo, open-source project, so timelines are best effort.

## Scope

**In scope**

- Code in this repository (the WinUI 3 app and the Python command-line tool)
- How the app downloads, stores and runs yt-dlp and FFmpeg
- The installer scripts and release packages published on GitHub

**Out of scope**

- Vulnerabilities in yt-dlp or FFmpeg themselves. Please report those to their own projects: [yt-dlp](https://github.com/yt-dlp/yt-dlp/security) and [FFmpeg](https://ffmpeg.org/security.html).
- Issues that need a device that is already compromised or physical access to it
- Problems on the websites being downloaded from
- Reports without a realistic security impact

## Safe testing

Please test only on your own machine and your own accounts. Do not access other people's data, and do not disrupt any service.

Thank you for reporting responsibly.
