-- Crea el volumen real de BF-ALMA-26 con datos sintéticos. Solo corre en una base terminada en _Volumen.
IF DB_NAME() NOT LIKE N'%[_]Volumen' THROW 50000, 'Ejecuta este script solo en la base de volumen.', 1;

DECLARE @filas int = 2412330;
DECLARE @campana int = (SELECT Id FROM Campana WHERE Codigo = 'BF-ALMA-26');

-- La campaña ya cerró: se amplía aquí para poder medir registros.
UPDATE Campana SET FechaFin = '2027-12-31' WHERE Id = @campana;

IF (SELECT COUNT_BIG(*) FROM Prospecto WHERE CampanaOrigenId = @campana) < @filas
BEGIN
    DELETE FROM Prospecto;

    -- Una fila cada 393 ms cubre del 20 al 30 de noviembre, hora de Bogotá.
    WITH Numeros AS (
        SELECT TOP (@filas) CAST(ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS int) AS n
        FROM sys.all_columns a CROSS JOIN sys.all_columns b
    )
    INSERT INTO Prospecto WITH (TABLOCK)
        (AnuncianteCodigo, CorreoNormalizado, CampanaOrigenId, Nombre, Celular, FechaRegistro, VersionPolitica, FechaAceptacion, Interacciones)
    SELECT 'ALMACENES-ANDINOS', CONCAT(N'persona', n, N'@example.com'), @campana, CONCAT(N'Persona Sintética ', n),
        CONCAT('3', RIGHT(CONCAT('000000000', n), 9)), f.Fecha, 'PTD-2026-11', f.Fecha, 1
    FROM Numeros
    CROSS APPLY (SELECT DATEADD(millisecond, n * 393, CAST('2026-11-20T05:00:00' AS datetime2(3))) AS Fecha) f
    ORDER BY n;

    UPDATE STATISTICS Prospecto WITH FULLSCAN;
END
