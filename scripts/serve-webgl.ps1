<#
.SYNOPSIS
  Serves Build/WebGL on http://localhost:<Port> with the headers Unity's gzip WebGL build needs.

.DESCRIPTION
  Uses Python's http.server with a tiny handler that adds Content-Encoding: gzip for *.gz files
  (the build has Decompression Fallback off, so plain static servers won't load it).
  Runs until Ctrl+C. Needs Python 3 on PATH.

.EXAMPLE
  .\scripts\serve-webgl.ps1            # then open http://localhost:8060
  .\scripts\serve-webgl.ps1 -Port 9000
#>
param(
    [int] $Port = 8060
)
. "$PSScriptRoot\_common.ps1"

$dir = Join-Path $RepoRoot 'Build\WebGL'
if (-not (Test-Path (Join-Path $dir 'index.html'))) { throw "No WebGL build at $dir. Run scripts\build-webgl.ps1 first." }
$python = Get-Command python -ErrorAction SilentlyContinue
if (-not $python) { throw "python not found on PATH." }

$server = @"
import http.server, socketserver, sys, os
os.chdir(sys.argv[1]); port = int(sys.argv[2])
class H(http.server.SimpleHTTPRequestHandler):
    def end_headers(self):
        p = self.path.split('?')[0]
        if p.endswith('.gz'):
            self.send_header('Content-Encoding', 'gzip')
            if p.endswith('.wasm.gz'): self.send_header('Content-Type', 'application/wasm')
            elif p.endswith('.js.gz'): self.send_header('Content-Type', 'application/javascript')
            elif p.endswith('.data.gz'): self.send_header('Content-Type', 'application/octet-stream')
        self.send_header('Cache-Control', 'no-store')
        super().end_headers()
    def guess_type(self, path):
        return 'application/octet-stream' if path.endswith('.gz') else super().guess_type(path)
socketserver.TCPServer.allow_reuse_address = True
with socketserver.TCPServer(('127.0.0.1', port), H) as httpd:
    print(f'Serving {os.getcwd()} at http://localhost:{port}  (Ctrl+C to stop)', flush=True)
    httpd.serve_forever()
"@
$serverFile = Join-Path $env:TEMP 'mayor_webgl_server.py'
Set-Content -Path $serverFile -Value $server -Encoding UTF8
Write-Step "http://localhost:$Port  (serving $dir)"
& $python.Source $serverFile $dir $Port
