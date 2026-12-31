# Repeating the offline measurements

The study includes no game files. These commands use PowerShell from this folder. The recorded measurements are in `results/`.

## Planner

The test was built with SDK 10.0.402 and run with .NET 10.0.16. The benchmark uses the same planner and example as the demo. The test launches a second instance of itself and uses a current-user-only named pipe. Both processes must be able to communicate.

```powershell
Push-Location planner
dotnet build -c Release
.\bin\Release\net10.0\Study.exe
Pop-Location
```

The first two tests discard 200 warm-up calls each. The larger cases have 9,998 irrelevant prior results and two relevant results. The test writes and removes its own temporary synthetic log. Times in `results/planner.txt` are microseconds. Divide by 1,000 for milliseconds. The benchmark uses the nearest-rank method and reports the lower middle observation for even sample sizes.

## Number recognition

This test uses the .NET Framework compiler, the Windows SDK 10.0.26100.0 metadata, Segoe UI Bold and Windows en-US OCR. It creates numerical test inputs in memory. No desktop image is read.

```powershell
Push-Location numbers
$net = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$md = 'C:\Program Files (x86)\Windows Kits\10\UnionMetadata\10.0.26100.0\Windows.winmd'
& "$net\csc.exe" /nologo /platform:x64 /optimize+ "/r:$md" "/r:$net\System.Runtime.WindowsRuntime.dll" "/r:$net\System.Runtime.dll" "/r:$net\System.Threading.Tasks.dll" /r:System.Drawing.dll ReadNumbers.cs
.\ReadNumbers.exe
Pop-Location
```

Each run writes `numbers/ocr-results.csv`. Compare the three text columns against the two reference runs. Timings in these CSVs are in milliseconds and cover recognition of a prepared bitmap only. Differences in fonts, language packs or OS builds may change results. Keep the results under `results/` for comparison.
