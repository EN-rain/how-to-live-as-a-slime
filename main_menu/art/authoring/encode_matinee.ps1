# Offline encode; art is written to a staging area only. Review before replacing in-game assets.
param(
    [Parameter(Mandatory=$true)][string]$Capture,
    [Parameter(Mandatory=$true)][string]$Ffmpeg
)
$ErrorActionPreference='Stop'
$frames=Join-Path $Capture 'takes'
$output=Join-Path $Capture 'rendered'
$null=New-Item -ItemType Directory -Force -Path $output
for($n=0;$n -lt 342;$n++){
    if(!(Test-Path -LiteralPath (Join-Path $frames ('{0:D4}.jpg' -f $n)))){ throw "Missing capture $n" }
}
# Camera and action are exactly periodic. Blend matching idle beats only, for the wind and shader clock.
# Open with the three-high tower. The next frame across the actual player seam is its native neighbour.
$graph=@(
   '[0:v]format=yuv420p,split=4[first][prior][tail][head]',
   '[first]trim=start_frame=130:end_frame=324,setpts=PTS-STARTPTS[opening]',
   '[prior]trim=start_frame=18:end_frame=130,setpts=PTS-STARTPTS[ending]',
   '[tail]trim=start_frame=324:end_frame=342,setpts=PTS-STARTPTS[old]',
   '[head]trim=end_frame=18,setpts=PTS-STARTPTS[new]',
   "[old][new]blend=all_expr='A*(0.5+0.5*cos(PI*N/18))+B*(0.5-0.5*cos(PI*N/18))':shortest=1[handoff]",
   '[opening][handoff][ending]concat=n=3:v=1:a=0,setpts=N/(30*TB)[final]'
) -join ';'
$video=Join-Path $output 'meadow_matinee.ogv'
$poster=Join-Path $output 'meadow_trail_poster.webp'
& $Ffmpeg -nostdin -y -hide_banner -loglevel error -framerate 30 -i "$frames\%04d.jpg" -filter_complex $graph -map '[final]' -r 30 -c:v libtheora -q:v 7 -g 64 -pix_fmt yuv420p -an $video
if($LASTEXITCODE -ne 0){throw 'Theora encoding failed'}
& $Ffmpeg -nostdin -y -hide_banner -loglevel error -i "$frames\0130.jpg" -frames:v 1 -c:v libwebp -quality 94 -compression_level 6 $poster
if($LASTEXITCODE -ne 0){throw 'WebP generation failed'}
Get-Item -LiteralPath $video,$poster | Select-Object Name,Length
