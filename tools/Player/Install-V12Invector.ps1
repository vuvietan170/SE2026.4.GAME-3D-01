param(
    [Parameter(Mandatory = $true)]
    [string] $Source
)

$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$project = Join-Path $repo 'HUS_Escape'
$sourcePath = (Resolve-Path -LiteralPath $Source).ProviderPath
$target = Join-Path $project 'Assets\LocalLicensedMotions\HUSV12Vendor'
if (Test-Path -LiteralPath (Join-Path $project 'Temp\UnityLockfile')) { throw 'Close the HUS Escape Editor before integration.' }
if (Test-Path -LiteralPath $target) { throw 'The local V12 vendor directory already exists.' }

$required = @(
    'Animator\Invector@BasicLocomotion.controller',
    '3D Models\Animations\Basic_FreeMovement.fbx',
    '3D Models\Animations\Basic_StrafeMoveset.fbx',
    '3D Models\Animations\Jump.anim',
    '3D Models\Animations\JumpMove.anim',
    '3D Models\Animations\Falling.anim',
    '3D Models\Animations\LandSoft.anim',
    'Scripts\CharacterController\vThirdPersonAnimator.cs',
    'Scripts\CharacterController\vThirdPersonController.cs',
    'Scripts\CharacterController\vThirdPersonMotor.cs'
)
foreach ($file in $required) {
    foreach ($name in $file,"$file.meta") {
        if (!(Test-Path -LiteralPath (Join-Path $sourcePath $name) -PathType Leaf)) { throw "Missing Invector file: $name" }
    }
}

foreach ($file in $required) {
    $destination = Join-Path $target $file
    [IO.Directory]::CreateDirectory((Split-Path -Parent $destination)) | Out-Null
    Copy-Item -LiteralPath (Join-Path $sourcePath $file) -Destination $destination
    Copy-Item -LiteralPath (Join-Path $sourcePath "$file.meta") -Destination "$destination.meta"
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'V12InvectorGroundDrive.cs.template') -Destination (Join-Path $target 'V12InvectorGroundDrive.cs')
