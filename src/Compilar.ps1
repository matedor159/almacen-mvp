param(
    [string]$Destino = (Join-Path $PSScriptRoot 'bin'),
    [ValidatePattern('^[0-9a-fA-F]{40}$')][string]$Huella,
    [uri]$ServidorTiempo
)

$ErrorActionPreference = 'Stop'
# Para certificados disponibles mediante el almacén personal de Windows (incluidos tokens compatibles).
if ($Huella -or $ServidorTiempo) {
    if (!$Huella -or !$ServidorTiempo) { throw 'Indica la huella del certificado y la URL de sello de tiempo del emisor.' }
    $firmador = (Get-Command signtool.exe -ErrorAction Stop).Source
    $cert = Get-Item "Cert:/CurrentUser/My/$Huella" -ErrorAction Stop
    if (!$cert.HasPrivateKey) { throw 'El certificado no tiene una clave de firma disponible.' }
}
function Firmar-Publicacion([string]$Ruta) {
    if (!$Huella) { return }
    & $firmador sign /sha1 $Huella /fd SHA256 /tr $ServidorTiempo.AbsoluteUri /td SHA256 $Ruta
    if ($LASTEXITCODE -ne 0) { throw "Falló la firma de $Ruta." }
    $firma = Get-AuthenticodeSignature -LiteralPath $Ruta
    if ($firma.Status -ne 'Valid' -or $firma.SignerCertificate.Thumbprint -ne $Huella -or !$firma.TimeStamperCertificate) {
        throw "No se pudo verificar el editor y el sello de tiempo de $Ruta."
    }
}
$Destino = [IO.Path]::GetFullPath($Destino)
$null = [IO.Directory]::CreateDirectory($Destino)
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$icono = Join-Path $PSScriptRoot 'Recursos\mvp.ico'
$imagen = Join-Path $PSScriptRoot 'Recursos\mvp.png'
$app = Join-Path $Destino 'AlmacenMVP.exe'
$instalador = Join-Path $Destino 'Instalar-Almacen-MVP.exe'
$comun = @('/nologo', '/target:winexe', '/optimize+', "/win32icon:$icono",
    "/resource:$icono,mvp.ico", "/resource:$imagen,mvp.png", '/reference:System.Runtime.Serialization.dll', '/reference:System.IO.Compression.dll')
$appFuentes = Get-ChildItem -LiteralPath $PSScriptRoot -Filter '*.cs' -Recurse |
    Where-Object { $_.FullName -notlike "$(Join-Path $PSScriptRoot 'Instalador')\*" } |
    Select-Object -ExpandProperty FullName
& $csc @comun "/out:$app" @appFuentes
if ($LASTEXITCODE -ne 0) { throw 'La aplicación no compiló.' }
Firmar-Publicacion $app
$instFuentes = @('Inicio\Editor.cs', 'Instalador\Instalador.cs', 'Interfaz\TemaYControles.cs') | ForEach-Object { Join-Path $PSScriptRoot $_ }
& $csc @comun "/out:$instalador" "/resource:$app,app.exe" '/reference:Microsoft.CSharp.dll' @instFuentes
if ($LASTEXITCODE -ne 0) { throw 'El instalador no compiló.' }
Firmar-Publicacion $instalador
Get-Item $app, $instalador
