$ErrorActionPreference='Stop'
$bin=(Resolve-Path src/bin/AlmacenMVP.exe).Path
[Reflection.Assembly]::LoadFrom($bin) | Out-Null
$d=[MvpAlmacen.Datos]::new()
$p=[MvpAlmacen.Producto]::new();$p.Codigo='PRUEBA';$p.Nombre='Cuaderno';$p.Unidad='Unidad';$p.Inicial=12
$d.Productos.Add($p)
$m=[MvpAlmacen.Movimiento]::new();$m.Entrada=$true;$m.Fecha=Get-Date
$l=[MvpAlmacen.Linea]::new();$l.Codigo=$p.Codigo;$l.Cantidad=8;$l.Costo=4;$m.Lineas.Add($l)
$d.Registrar($m)
if ($d.Stock($p) -ne 20){throw 'Saldo inicial incorrecto'}
$f=[Collections.Generic.List[MvpAlmacen.Medicion]]::new()
$v=[MvpAlmacen.Medicion]::new();$v.Codigo=$p.Codigo;$v.Base=20;$v.Fisico=18;$f.Add($v)
$a=[MvpAlmacen.AlmacenLocal]::new((Join-Path $env:TEMP ([guid]::NewGuid().ToString())))
$d.CambiarClave([guid]::NewGuid().ToString())
$d.Borrador=$f;$a.Guardar($d);$d=$a.Abrir()
if($d.Borrador[0].Fisico -ne 18 -or $d.Stock($p) -ne 20){throw 'Borrador incorrecto'}
$d.AplicarConteo($d.Borrador,'Encargado','Dos unidades dañadas')
if($d.Stock($p) -ne 18 -or $d.Conteos[0].Id -ne 'AJU-000001'){throw 'Ajuste incorrecto'}
try {$d.AplicarConteo($f,'Encargado','Reintento'); throw 'Aceptó medición desactualizada'} catch {if($_.Exception.Message -notmatch 'Cambió el stock'){throw}}
$a.Guardar($d);$d=$a.LeerCopia((Join-Path $a.Carpeta 'almacen.json'))
$assembly=[MvpAlmacen.Datos].Assembly
$form=[Activator]::CreateInstance($assembly.GetType('MvpAlmacen.Ventana'),@($a,$d))
$null=$form.GetType().GetMethod('ConteoFisico','Instance,NonPublic').Invoke($form,@())
$null=$form.GetType().GetMethod('Kardex','Instance,NonPublic').Invoke($form,@($p))
function Find-Grid($control){if($control -is [Windows.Forms.DataGridView]){return ,$control};foreach($child in $control.Controls){$grid=Find-Grid $child;if($null -ne $grid){return ,$grid}}}
$g=Find-Grid $form
if($g.Rows.Count -ne 3 -or $g.Rows[2].Cells['Saldo'].Value -ne 18 -or $g.Rows[2].Cells['Responsable'].Value -ne 'Encargado'){throw 'Kardex incorrecto'}
$form.Dispose()
$inst=[Reflection.Assembly]::LoadFrom((Resolve-Path src/bin/Instalar-Almacen-MVP.exe).Path)
$stream=$inst.GetManifestResourceStream('app.exe')
$hash=[BitConverter]::ToString([Security.Cryptography.SHA256]::Create().ComputeHash($stream)).Replace('-','')
if ($hash -ne (Get-FileHash $bin).Hash){throw 'Instalador no coincide'}
'OK: borrador, ajuste, conflicto, respaldo, pantallas, saldo y ejecutable empaquetado.'

