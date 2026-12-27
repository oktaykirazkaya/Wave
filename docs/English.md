# Wave Download Manager

**[Wave website](https://wavedm.tr/)** · [Download for Windows x64](https://github.com/oktaykirazkaya/Wave/releases/latest) · [Türkçe](../README.md) · [Roadmap (Turkish)](../ROADMAP.md) · [Report an issue](https://github.com/oktaykirazkaya/Wave/issues) · [Support Wave](https://buymeacoffee.com/oktaykirazkaya)

Run the **Wave-Setup-…exe** installer and select English. The installer includes .NET and the media tools. Choose **New download**, paste one HTTP or HTTPS link per line and select a destination. Wave runs one to six downloads at once and supports four parallel ranges when the server allows safe resumption.

Click **Downloads**, **Library** or **Tools** to collapse or expand that section. Wave remembers your choices.

In Modern view, each download appears as a book with a cover that reflects the file type. When the total size is known, the water level shows progress. Select a book to see its source, location and controls. After seven days, unpinned books also appear in Archive. Files stay in their original folders. Use **Queue & schedule** to set concurrency and plan overnight transfers.

Use **Settings → Open Wave guide** to explore the controls. Choose Next or Back, press Esc to exit, or click a highlighted button to end the tour and open that control.

The first time you close the window, choose **Minimize to tray** or **Exit Wave**. Check **Remember my choice** before choosing an action to use it on future closes. Leave it unchecked to be asked again. Change this preference under **Settings → When closing the window**. **Exit** in the tray menu always quits Wave.

Use the sidebar arrow to switch to icons. Folded groups stay hidden. Select multiple downloads with the checkmark, click a boat to locate its file, or open the queue from the lighthouse to schedule sleep or shutdown. Settings include sea effects, optional clipboard suggestions and startup with Windows.

With extension 0.4.14, open **Page links** to filter and select links. Batch transfer opens a confirmation window in Wave 0.6.8. With older versions, copy the selection and press Ctrl+V in Wave.

![Wave showing the download shelf and a sample video cover](wave-en.png)

## Browser integration

In Wave, open **Connect browser**, select your browser and click **Enable integration**. For Chrome, open the extension folder from the same window.

- Firefox — [open Wave on Firefox Add-ons](https://addons.mozilla.org/en-US/firefox/addon/wave-download-manager/), click **Add to Firefox** and confirm the permissions.
- Edge — [open Wave on Microsoft Edge Add-ons](https://microsoftedge.microsoft.com/addons/detail/knoffpfahhphklkganefnjnebcenelbh), select **Get**, then **Add extension**. Requires Wave 0.6.6 or later.
- Chrome — open `chrome://extensions`, enable developer mode and load the unpacked `extension` directory.

Refresh the page. Use the context menu or **Alt + Shift + W** to send a file. You can turn off automatic capture in the extension menu.

Supported videos can be saved as MKV. **≈** marks an estimate. Wave 0.6.8 keeps partial data for supported video sources. An incomplete fragment may be fetched again. Servers without byte ranges may require re-reading the saved prefix to verify it. Some YouTube sources require Node.js. Only download content you have permission to save. DRM and authenticated streams may be unavailable.

## Updates and privacy

Use **Settings → Check for updates** or opt in to automatic updates at startup. Wave checks GitHub Releases, validates the installer signature and version and waits for active transfers to finish. The detached signature is for Wave’s updater.

Wave stores download URLs including query parameters in plain text in `%LOCALAPPDATA%\Akis\library.json`. Do not post private links or this file in issues. Browser cookies are not copied. The extension may pass the player’s origin with media links.

[Build instructions](Build.md) · [MIT license](../LICENSE) · [Third-party notices](../THIRD-PARTY.md)
