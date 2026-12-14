"""Runs only focused UI checks in the existing project; outputs/cache stay on D:."""
import argparse, datetime, json, pathlib, subprocess, time
p = argparse.ArgumentParser()
p.add_argument('label'); p.add_argument('--platform'); p.add_argument('--filter'); p.add_argument('--method')
p.add_argument('--output', default=r'D:\Game3D-01\IntegrationBackups\phase18d-20261130-235834')
a = p.parse_args(); out = pathlib.Path(a.output); out.mkdir(parents=True, exist_ok=True)
(out/'Cache/GI').mkdir(parents=True, exist_ok=True)
cmd = [r'C:\Program Files\Unity\Hub\Editor\6000.6.5f1\Editor\Unity.exe', '-batchmode', '-projectPath', str(pathlib.Path('HUS_Escape').resolve()), '-giCustomCacheLocation', str(out/'Cache/GI'), '-logFile', str(out/(a.label+'-editor.log'))]
if a.platform: cmd += ['-runTests', '-testPlatform', a.platform, '-testFilter', a.filter, '-testResults', str(out/(a.label+'.xml'))]
if a.method: cmd += ['-executeMethod', a.method, '-phase18Output', str(out)]
(out/(a.label+'-command.json')).write_text(json.dumps(cmd, indent=2), encoding='utf-8')
began = time.monotonic(); timed_out = False
with open(out/(a.label+'-stdout.log'), 'w', encoding='utf-8') as stdout:
    process = subprocess.Popen(cmd, stdout=stdout, stderr=subprocess.STDOUT)
    try: code = process.wait(timeout=420)
    except subprocess.TimeoutExpired: timed_out = True; process.kill(); code = process.wait()
result = dict(exitCode=code, timeout=timed_out, seconds=time.monotonic()-began, pid=process.pid)
(out/(a.label+'-process.json')).write_text(json.dumps(result, indent=2), encoding='utf-8'); print(json.dumps(result))
