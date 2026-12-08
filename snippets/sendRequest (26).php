<?php
$context  = stream_context_create($settings);
$result = file_get_contents($url_path, false, $context);
if ($result === false) { }
return json_decode($result, true);