Get-ChildItem -Path (Join-Path $PSScriptRoot 'Dining') -Filter '*.cs' | ForEach-Object { $_.FullName }
Get-ChildItem -Path (Join-Path $PSScriptRoot 'Kitchen') -Filter '*.cs' | ForEach-Object { $_.FullName }
'/resource:assets\food\food.png,Food'
'/resource:assets\motion\idle-sheet.png,Idle'
