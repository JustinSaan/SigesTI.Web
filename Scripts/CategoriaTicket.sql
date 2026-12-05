/*
 * Categoría de los tickets. Se elige o se escribe al registrar el ticket y
 * se administra desde el botón "Categorías" de Control de acceso.
 * El ticket guarda el nombre (Tickets.Categoria). No sale en la tabla ni en el reporte.
 * Se puede ejecutar más de una vez: solo crea lo que falta.
 */

IF COL_LENGTH(N'dbo.Tickets', N'Categoria') IS NULL
BEGIN
    ALTER TABLE dbo.Tickets ADD Categoria NVARCHAR(100) NULL;
END
GO

IF OBJECT_ID(N'dbo.CategoriasTicket', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CategoriasTicket
    (
        IdCategoria INT IDENTITY(1, 1) NOT NULL CONSTRAINT PK_CategoriasTicket PRIMARY KEY,
        Nombre      NVARCHAR(100) NOT NULL,
        Activo      BIT NOT NULL CONSTRAINT DF_CategoriasTicket_Activo DEFAULT 1
    );

    -- con la intercalación sin mayúsculas (CI) "Error" y "error " cuentan como la misma
    CREATE UNIQUE INDEX UX_CategoriasTicket_Nombre ON dbo.CategoriasTicket (Nombre);
END
GO

-- Las categorías que ya tienen los tickets pasan al catálogo, sin espacios de más
INSERT INTO dbo.CategoriasTicket (Nombre)
SELECT DISTINCT LTRIM(RTRIM(t.Categoria))
FROM dbo.Tickets t
WHERE LTRIM(RTRIM(ISNULL(t.Categoria, N''))) <> N''
  AND NOT EXISTS (SELECT 1 FROM dbo.CategoriasTicket c WHERE c.Nombre = LTRIM(RTRIM(t.Categoria)));
GO

-- Los tickets quedan escritos igual que en el catálogo
UPDATE t SET Categoria = c.Nombre
FROM dbo.Tickets t
INNER JOIN dbo.CategoriasTicket c ON c.Nombre = LTRIM(RTRIM(t.Categoria))
WHERE t.Categoria COLLATE Latin1_General_BIN <> c.Nombre COLLATE Latin1_General_BIN;
GO
