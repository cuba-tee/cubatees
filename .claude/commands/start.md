# Start CubaTees

Run `mkdir -p ./logs && nohup bash ./scripts/start.sh > ./logs/start.log 2>&1 &` to launch all services in the background.

Wait 20 seconds, then run `tail -40 ./logs/start.log` to check the startup output.

Report the results to the user. If the log shows "All Running", the system is up. If any step shows a failure, show the relevant error and suggest checking the specific log file under `logs/`.
