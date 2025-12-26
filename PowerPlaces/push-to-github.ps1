#!/bin/bash
# Script to push PowerPlaces repository to GitHub
# Usage: ./push-to-github.ps1 <YOUR_NEW_TOKEN>

param(
    [Parameter(Mandatory=$true)]
    [string]$Token
)

$repoPath = "C:\Users\t_ant\source\repos\PowerPlaces"
$username = "AnToXa20"
$repoName = "PowerPlaces"

Set-Location $repoPath

# Configure git
git config --global user.name "AnToXa20"
git config --global user.email "Antoo12345@yandex.ru"

# Add remote with token
$remoteUrl = "https://${username}:${Token}@github.com/${username}/${repoName}.git"
git remote remove origin 2>$null
git remote add origin $remoteUrl

# Rename branch to main
git branch -M main

# Try to push
Write-Host "Pushing to GitHub..."
git push -u origin main

Write-Host "Done! Your repository should now be available at: https://github.com/${username}/${repoName}"
