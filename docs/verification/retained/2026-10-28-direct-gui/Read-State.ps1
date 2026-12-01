param([Parameter(Mandatory)][string]$Output)
$ErrorActionPreference='Stop'
function ReadExact([IO.Stream]$stream,[int]$count){
 $buffer=[byte[]]::new($count);$offset=0
 while($offset -lt $count){$task=$stream.ReadAsync($buffer,$offset,$count-$offset);if(-not $task.Wait(12000)){throw 'Readonly IPC read timeout'};$n=$task.Result;if($n -le 0){throw 'Readonly IPC closed'};$offset+=$n}
 return ,$buffer
}
function Receive([IO.Stream]$stream){$prefix=ReadExact $stream 4;$length=[BitConverter]::ToInt32($prefix,0);if($length -le 0 -or $length -gt 1048576){throw 'Invalid IPC size'};$body=ReadExact $stream $length;return ([Text.Encoding]::UTF8.GetString($body)|ConvertFrom-Json)}
function Send([IO.Stream]$stream,$body){$bytes=[Text.Encoding]::UTF8.GetBytes(($body|ConvertTo-Json -Depth 12 -Compress));$prefix=[BitConverter]::GetBytes([int]$bytes.Length);$stream.Write($prefix,0,4);$stream.Write($bytes,0,$bytes.Length);$stream.Flush()}
function Envelope([string]$kind){return [ordered]@{kind=$kind;protocolVersion=@{major=1;minor=1};messageId=[guid]::NewGuid().ToString();sentAtUtc=[DateTimeOffset]::UtcNow.ToString('o')}}
$pipe=[IO.Pipes.NamedPipeClientStream]::new('.','Jiaolong.ControlCenter.v1',[IO.Pipes.PipeDirection]::InOut,[IO.Pipes.PipeOptions]::Asynchronous)
try{
 $pipe.Connect(10000);$hello=Envelope 'hello';$hello.clientVersion='1.0.113';Send $pipe $hello;$ack=Receive $pipe
 if($ack.kind -ne 'helloAck' -or $ack.replyToMessageId -ne $hello.messageId){throw 'Unexpected handshake'}
 $result=@{CapturedAt=[DateTimeOffset]::Now.ToString('o');Hello=$ack}
 foreach($operation in @('getDeviceState','getSnapshot')){
  $request=Envelope 'request';$request.operationId=[guid]::NewGuid().ToString();$request.operation=$operation;$request.deadlineUtc=[DateTimeOffset]::UtcNow.AddSeconds(10).ToString('o');$request.payload=@{}
  Send $pipe $request;$response=Receive $pipe
  if($response.kind -ne 'response' -or $response.replyToMessageId -ne $request.messageId -or $response.status -ne 'success'){throw "Readonly operation failed: $operation $($response.error.code)"}
  $result[$operation]=$response.payload
 }
 $result | ConvertTo-Json -Depth 100 | Set-Content -LiteralPath $Output -Encoding utf8
 [pscustomobject]@{Captured=$true;ServiceVersion=$ack.serviceVersion;Output=$Output;ReadOnlyOperations=2}|ConvertTo-Json -Compress
}finally{$pipe.Dispose()}
