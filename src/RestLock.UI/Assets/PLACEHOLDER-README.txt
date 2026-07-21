PLACEHOLDER — Replace this file with the actual app icon.

The build expects `app.ico` to exist in this folder (see `<ApplicationIcon>`
in `RestLock.UI.csproj` and `SetupIconFile` in `installer.iss`).

To generate an icon:
  1. Generate a 512x512 PNG (use AI image generation, Figma, Photopea, etc.)
  2. Convert to multi-resolution .ico (16, 32, 48, 64, 128, 256, 512 sizes)
     - Online: https://icoconvert.com/ (free, easy)
     - Command line: `magick input.png -define icon:auto-resize=16,32,48,64,128,256,512 app.ico`
     - PowerShell: use the IconLib NuGet package
  3. Save as `app.ico` in this folder, replacing this placeholder file.

Until you replace this file, the build will fail with:
  error MSB3103: Invalid Resx file. Could not find file '...\Assets\app.ico'.
