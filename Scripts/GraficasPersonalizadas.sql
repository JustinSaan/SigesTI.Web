/*
 * Gráficas personalizadas de Indicadores y Métricas.
 * Se administran desde el botón "Gráficas personalizadas" de Indicadores;
 * las activas salen en pantalla, al imprimir y en el PDF.
 * Se puede ejecutar más de una vez: solo crea lo que falta.
 */

IF OBJECT_ID(N'dbo.GraficasPersonalizadas', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.GraficasPersonalizadas
    (
        IdGrafica      INT IDENTITY(1, 1) NOT NULL CONSTRAINT PK_GraficasPersonalizadas PRIMARY KEY,
        Titulo         NVARCHAR(100) NOT NULL,
        Fuente         NVARCHAR(30)  NOT NULL,   -- tickets, tareas, respaldos, campana, solicitudes
        AgruparPor     NVARCHAR(30)  NOT NULL,
        TipoGrafica    NVARCHAR(20)  NOT NULL,   -- Dona, Barras, Ranking, Columnas
        Maximo         INT NOT NULL CONSTRAINT DF_GraficasPersonalizadas_Maximo DEFAULT 10,
        FiltroCampo    NVARCHAR(30)  NULL,
        FiltroOperador NVARCHAR(10)  NULL,       -- igual, contiene, distinto
        FiltroValor    NVARCHAR(150) NULL,
        Activa         BIT NOT NULL CONSTRAINT DF_GraficasPersonalizadas_Activa DEFAULT 1,
        Orden          INT NOT NULL CONSTRAINT DF_GraficasPersonalizadas_Orden DEFAULT 0,
        FechaCreacion  DATETIME2 NOT NULL CONSTRAINT DF_GraficasPersonalizadas_Fecha DEFAULT SYSDATETIME()
    );
END
GO
