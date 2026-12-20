# usage: check.ps1 name... [3840,2160]   text overflow / overlap / small type / banned words report
$Size = '1920,1080'; $Names = @()
foreach ($a in $args) { if ($a -match ',') { $Size = $a } else { $Names += $a } }
$D = 'E:/Projects/Gravemarch/docs/briefs/deeds_visuals'
foreach ($n in $Names) {
  $o = & "C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe" --headless=new --disable-gpu --allow-file-access-from-files --virtual-time-budget=6000 --window-size=$Size --dump-dom "file:///$D/$n.html" | Out-String
  if ($o -match 'CHK:([\s\S]*?):END') { "== $n"; [System.Net.WebUtility]::HtmlDecode($matches[1]) } else { "== $n NO REPORT" }
}
