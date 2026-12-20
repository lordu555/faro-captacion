-- Compara las lecturas lógicas de contar, saltar con OFFSET y usar el cursor, en la base que crea medir.ps1.
-- Las variables evitan mostrar las filas: solo interesan los mensajes «logical reads».
SET NOCOUNT ON;
DECLARE @campana int = (SELECT Id FROM Campana WHERE Codigo = 'BF-ALMA-26');
DECLARE @saltar int = (48210 - 1) * 50;

-- Última fila de la página 48.209: es el cursor con el que se pide la 48.210.
DECLARE @fecha datetime2(3), @id bigint;
SELECT @fecha = FechaRegistro, @id = Id FROM Prospecto WHERE CampanaOrigenId = @campana
ORDER BY FechaRegistro DESC, Id DESC OFFSET @saltar - 1 ROWS FETCH NEXT 1 ROWS ONLY;

DECLARE @total int, @ultimo bigint, @nombre nvarchar(80), @correo nvarchar(120), @celular char(10), @interacciones int;
SET STATISTICS IO ON;

PRINT '== COUNT';
SELECT @total = COUNT(*) FROM Prospecto WHERE CampanaOrigenId = @campana;

PRINT '== OFFSET';
SELECT @ultimo = Id, @nombre = Nombre, @correo = CorreoNormalizado, @celular = Celular, @interacciones = Interacciones
FROM Prospecto WHERE CampanaOrigenId = @campana
ORDER BY FechaRegistro DESC, Id DESC OFFSET @saltar ROWS FETCH NEXT 51 ROWS ONLY;
PRINT CONCAT('Fila final: ', @ultimo);

PRINT '== Cursor';
SELECT TOP (51) @ultimo = Id, @nombre = Nombre, @correo = CorreoNormalizado, @celular = Celular, @interacciones = Interacciones
FROM Prospecto WHERE CampanaOrigenId = @campana
    AND FechaRegistro <= @fecha AND (FechaRegistro < @fecha OR Id < @id)
ORDER BY FechaRegistro DESC, Id DESC;
PRINT CONCAT('Fila final: ', @ultimo);
