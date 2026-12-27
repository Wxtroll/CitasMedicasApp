-- Ejecutar también en bases existentes. No cambia pacientes, estados ni horarios.
USE CitasMedicas;
GO
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET ARITHABORT ON;
SET NUMERIC_ROUNDABORT OFF;
SET XACT_ABORT ON;

BEGIN TRANSACTION;

IF COL_LENGTH('dbo.Citas', 'Version') IS NULL
    ALTER TABLE dbo.Citas ADD Version ROWVERSION NOT NULL;

IF OBJECT_ID('dbo.UX_Citas_Medico_FechaHora', 'UQ') IS NOT NULL
    ALTER TABLE dbo.Citas DROP CONSTRAINT UX_Citas_Medico_FechaHora;

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID('dbo.Citas') AND name = 'UX_Citas_Medico_FechaHora'
)
    CREATE UNIQUE INDEX UX_Citas_Medico_FechaHora
        ON dbo.Citas(MedicoId, FechaHora) WHERE Estado <> N'Cancelada';

COMMIT;
GO
