#!/bin/bash
set -eu
cd /daily
umask 077
sql() {
  /opt/mssql-tools18/bin/sqlcmd -S deadliner-db -U sa -C -b -l 8 -t 1800 -d Deadliner -Q "$1"
}
once() {
  local day target temp
  day=$(date +%F)
  target="Deadliner_$day.bak"
  if [[ -s "$target" && -s "$target.sha256" ]]; then return 0; fi
  temp="/daily/.Deadliner_$day.inprogress"
  sql "IF DB_ID('Deadliner') IS NULL OR OBJECT_ID('dbo.Zakazy') IS NULL THROW 50001, 'Database not ready', 1;
BACKUP DATABASE [Deadliner] TO DISK=N'$temp' WITH COPY_ONLY, INIT, CHECKSUM;
RESTORE VERIFYONLY FROM DISK=N'$temp' WITH CHECKSUM;" || return 1
  [[ -s "$temp" ]] || return 1
  if [[ -e "$target" ]]; then
    mv "$target" "$target.saved-$(date +%s)" || return 1
  fi
  mv "$temp" "$target" || return 1
  sha256sum "$target" > "$target.sha256.tmp" || return 1
  mv "$target.sha256.tmp" "$target.sha256" || return 1
  echo "$(date -Is) Verified $target"
}
while true; do
  once || echo "$(date -Is) Backup failed, retry in 5 minutes" >&2
  sleep 300
done
