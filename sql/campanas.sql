-- Carga las campañas de la especificación. Se puede ejecutar varias veces.
INSERT INTO Campana (Codigo, AnuncianteCodigo, Nombre, Canal, FechaInicio, FechaFin)
SELECT v.Codigo, v.AnuncianteCodigo, v.Nombre, v.Canal, v.FechaInicio, v.FechaFin
FROM (VALUES
    ('BF-ALMA-26',  'ALMACENES-ANDINOS', N'Black Friday Almacenes Andinos', N'Pauta digital y activaciones',        '2026-11-20', '2026-11-30'),
    ('NAV-ALMA-26', 'ALMACENES-ANDINOS', N'Temporada navideña',             N'Activaciones en centros comerciales', '2026-12-01', '2027-01-31'),
    ('HOG-ALMA-26', 'ALMACENES-ANDINOS', N'Hogar y decoración',             N'Pauta digital',                       '2026-12-05', '2027-03-31'),
    ('FIB-CONE-26', 'CONECTA-HOGAR',     N'Fibra hogar 600 megas',          N'Pauta digital',                       '2026-10-01', '2027-03-31')
) AS v (Codigo, AnuncianteCodigo, Nombre, Canal, FechaInicio, FechaFin)
WHERE NOT EXISTS (SELECT 1 FROM Campana c WHERE c.Codigo = v.Codigo);
