#!/bin/sh
set -eu
sql=/opt/mssql-tools/bin/sqlcmd
"$sql" -S sqlserver -U sa -C -b -Q "IF DB_ID('ErpIntegrations') IS NULL CREATE DATABASE ErpIntegrations"
run() { "$sql" -S sqlserver -U sa -C -b -d ErpIntegrations "$@"; }
ready=$(run -h -1 -W -Q "SET NOCOUNT ON; SELECT IIF(OBJECT_ID('dbo.DemoInitialized') IS NULL, 0, 1)")
[ "$ready" != "1" ] || exit 0
{
    echo 'SET XACT_ABORT ON; BEGIN TRANSACTION;'
    echo GO
    cat /db/schema.sql /db/procedures/*.sql /db/seed.sql
    echo 'CREATE TABLE dbo.DemoInitialized (Id int PRIMARY KEY); COMMIT;'
} | run -e
