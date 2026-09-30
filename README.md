# Hugo-Utils
![license](https://img.shields.io/badge/license-MIT-blue) ![type](https://img.shields.io/badge/type-app-orange) ![platform](https://img.shields.io/badge/platform-Windows-red)

A desktop application built with Electron and Node.js, offering diverse functionalities including a computer shutdown timer, a randomizer, system cleaning and optimization tools, and more.

> ⚠️ **NOT CROSS-PLATFORM** ⚠️  
> The application is currently exclusive to Windows. Cross-platform functionality will be implemented in future updates.

<p align="center">
    <img src="src/img/icons/icon_128px.png">
</p>

## 🛠️ Build With 
| Technology                                                            | Description                                                                                                                                                   |
|-----------------------------------------------------------------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------|
| [Node.js](https://nodejs.org/en/)                                     | A runtime environment that allows JavaScript to be executed outside of a web browser, commonly used for building server-side and networking applications. |
| [Electron](https://www.electronjs.org/)                               | A framework for building cross-platform desktop applications with web technologies like JavaScript, HTML, and CSS.                                        |
| [JavaScript](https://developer.mozilla.org/en-US/docs/Web/JavaScript) | A versatile scripting language primarily used for creating dynamic content on websites.                                                                   |

## 📄 License 
This project is licensed under the [MIT](./LICENSE) license.

## 📦 How to setup
This section provides instructions on how to set up the application for optimal functionality.

### Prerequisites
---
Install Node.js 24 LTS (including npm); the minimum supported version is 22.12.0. Electron 44 requires 64-bit Windows (x64 or ARM64). No VS Code, Visual Studio Build Tools, Python, Chocolatey, or optional Node.js native build tools are required.

No Idle uses Windows PowerShell and the .NET Framework included with Windows to access the Windows cursor APIs. It retains screen selection, continuous movement, timed movement, active/pause intervals, and cancellation when the mouse is moved vertically. Display coordinates are converted to physical pixels for scaled monitors. PowerShell must be allowed to run local scripts and load .NET types.

### Installation
---
First, you need to download the application. You can do this from the [Releases](https://github.com/HugoRamosEs/Hugo-Utils/releases)  section. Alternatively, you can download the source code from ```<> Code``` and then click on ```Download ZIP```. However, please note that this version may include features that are still in development and not yet available in the official release.

After downloading, you need to extract the .zip file and navigate into the extracted folder. Within this folder, locate a file named ```install.bat```. Run this file normally (administrator privileges are not required) and then follow the subsequent steps provided.

![install](src/img/git/install.png)

Once executed without any errors, the app should now be operational.

To update after a failed RobotJS installation, run install.bat again. It removes the obsolete dependencies and downloads Electron without compiling native modules. Start the app using start.bat or the generated shortcut.

### Dependency maintenance

`package-lock.json` records the tested dependency tree. The installer uses `npm ci --ignore-scripts`, followed by `npm run install:electron` to download the runtime explicitly. Close Hugo-Utils before reinstalling dependencies.

The maintained `@vscode/sudo-prompt` package provides the existing Windows UAC prompts for maintenance operations. It is a standalone JavaScript library and does not require VS Code or native compilation. TP-Link support remains on 5.0.0, its latest published version at the time of this update.

Run `npm test` for automated regression tests and `npm run test:smoke` on Windows for hidden-window Electron checks. The smoke checks simulate system commands; they do not shut down the computer, clean disks, or control real devices. Run `npm audit` to check currently reported dependency vulnerabilities. A clean audit is not a guarantee that the application has no security issues.
