# One-click GitHub Submission Script for Windows PowerShell
# Usage: Right-click -> Run with PowerShell (or run: .\push_to_github.ps1)

$ErrorActionPreference = "Stop"

Write-Host "=== Unity Slot Game GitHub Submission Helper ===" -ForegroundColor Cyan

if (-not (Test-Path ".git")) {
    Write-Host "ERROR: Run this script inside the unzipped UnitySlotGame folder (next to README.md)." -ForegroundColor Red
    exit 1
}

$repoUrl = Read-Host "Paste your PUBLIC GitHub repo URL (e.g. https://github.com/username/unity-slot-game.git)"
if ([string]::IsNullOrWhiteSpace($repoUrl)) {
    Write-Host "ERROR: Repo URL cannot be empty." -ForegroundColor Red
    exit 1
}

Write-Host "`nStaging any new Unity scene, ScriptableObjects, .meta files, and native Build/WebGL..." -ForegroundColor Yellow
git add .
$pending = git status --porcelain
if ($pending) {
    git commit -m "build: add Unity MainScene, ScriptableObjects, and native WebGL build"
} else {
    Write-Host "Working tree already clean; pushing existing commits." -ForegroundColor Green
}

$existingRemote = git remote get-url origin 2>$null
if ($existingRemote) {
    git remote set-url origin $repoUrl
} else {
    git remote add origin $repoUrl
}

git branch -M main
Write-Host "`nPushing main branch and full commit history to GitHub..." -ForegroundColor Cyan
git push -u origin main

Write-Host "`nDONE! Open $repoUrl in your browser and verify:" -ForegroundColor Green
Write-Host "  1. Repo is PUBLIC"
Write-Host "  2. Build/WebGL/ folder is present"
Write-Host "  3. Library/ folder is NOT present"
Write-Host "  4. Submit the GitHub URL on Internshala!"
