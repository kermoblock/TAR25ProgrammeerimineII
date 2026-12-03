-- Ei kuva mõjutatud ridade arvu
SET NOCOUNT ON;

-- Loome skeemi, kui seda pole olemas
IF SCHEMA_ID(N'IndexLab') IS NULL EXEC(N'CREATE SCHEMA IndexLab');

-- Kustutame vanad tabelid
IF OBJECT_ID(N'IndexLab.TicketEvent', N'U') IS NOT NULL DROP TABLE IndexLab.TicketEvent;
IF OBJECT_ID(N'IndexLab.Ticket', N'U') IS NOT NULL DROP TABLE IndexLab.Ticket;

-- Loome piletite tabeli
CREATE TABLE IndexLab.Ticket
(
    TicketId bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_Ticket PRIMARY KEY CLUSTERED, -- Pileti ID
    TenantId int NOT NULL, -- Rentniku ID
    Status varchar(12) NOT NULL, -- Pileti staatus
    Priority tinyint NOT NULL, -- Prioriteet
    CreatedAt datetime2(3) NOT NULL, -- Loomise aeg
    AssigneeId bigint NULL, -- Vastutava töötaja ID
    Subject nvarchar(200) NOT NULL -- Pealkiri
);

-- Loome sündmuste tabeli
CREATE TABLE IndexLab.TicketEvent
(
    EventId bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_TicketEvent PRIMARY KEY CLUSTERED, -- Sündmuse ID
    TicketId bigint NOT NULL, -- Seotud pileti ID
    EventAt datetime2(3) NOT NULL, -- Sündmuse aeg
    Kind varchar(16) NOT NULL, -- Sündmuse tüüp
    Body nvarchar(max) NULL, -- Sündmuse sisu
    CONSTRAINT FK_TicketEvent_Ticket FOREIGN KEY(TicketId) REFERENCES IndexLab.Ticket(TicketId) -- Tabelite seos
);

-- Genereerime 40 000 testpiletit
;WITH N AS
(
    SELECT TOP (40000) ROW_NUMBER() OVER(ORDER BY (SELECT NULL)) AS n
    FROM sys.all_objects a CROSS JOIN sys.all_objects b
)
INSERT IndexLab.Ticket(TenantId,Status,Priority,CreatedAt,AssigneeId,Subject)
SELECT
    CASE WHEN n%4=0 THEN 1 ELSE 2+(n%49) END, -- Rentnik
    CASE WHEN n%10<4 THEN 'Open' WHEN n%10<8 THEN 'Closed' ELSE 'Pending' END, -- Staatus
    CONVERT(tinyint,n%5), -- Prioriteet
    DATEADD(second,-CONVERT(int,n%31536000),CONVERT(datetime2(3),'2025-01-01')), -- Loomise aeg
    CASE WHEN n%7=0 THEN NULL ELSE n%900+1 END, -- Töötaja
    CONCAT(N'Pilet ',n) -- Pealkiri
FROM N;

-- Lisame piletitele sündmused
INSERT IndexLab.TicketEvent(TicketId,EventAt,Kind,Body)
SELECT
    t.TicketId,
    DATEADD(minute,(v.n/2)*7,t.CreatedAt), -- Sündmuse aeg
    CASE v.n%4 WHEN 0 THEN 'Comment' WHEN 1 THEN 'Status' WHEN 2 THEN 'Assign' ELSE 'System' END, -- Sündmuse tüüp
    REPLICATE(CONVERT(nvarchar(max),N'x'),100) -- Sündmuse sisu
FROM IndexLab.Ticket t
CROSS JOIN (VALUES(1),(2),(3),(4),(5),(6),(7),(8),(9),(10),(11),(12)) v(n)
WHERE v.n <= 1+(t.TicketId%12); -- Sündmuste arv

-- Esimene indeks rentniku ja loomise aja järgi
CREATE INDEX IX_Ticket_Tenant_Created
ON IndexLab.Ticket(TenantId,CreatedAt)
INCLUDE(Status,Priority);

-- Teine indeks rentniku, staatuse ja loomise aja järgi
CREATE INDEX IX_Ticket_Tenant_Status_Created
ON IndexLab.Ticket(TenantId,Status,CreatedAt)
INCLUDE(Priority);


 --1.1

-- Määrame rentniku, kelle pileteid soovime kuvada
DECLARE @TenantId int = 1;
DECLARE @LastPriority tinyint = NULL;
DECLARE @LastCreatedAt datetime2(3) = NULL;
DECLARE @LastTicketId bigint = NULL;


-- Võtame maksimaalselt 40 piletit
SELECT TOP (40)
       TicketId,
       TenantId,
       Status,
       Priority,
       CreatedAt,
       AssigneeId,
       Subject

-- Andmed loetakse Ticket tabelist
FROM IndexLab.Ticket
WHERE TenantId = @TenantId
  AND Status = 'Open'

-- Lehekülgjaotuse tingimus
  AND
  (
      @LastTicketId IS NULL
      OR Priority < @LastPriority
      OR
      (
          Priority = @LastPriority
          AND CreatedAt < @LastCreatedAt
      )
      OR
      (
          Priority = @LastPriority
          AND CreatedAt = @LastCreatedAt
          AND TicketId < @LastTicketId
      )
  )
-- Määrame piletite kuvamise järjestuse
ORDER BY
    Priority DESC,
    CreatedAt DESC,
    TicketId DESC;


--1.2

-- (a) staatusele Open spetsialiseeritud filtered index 

CREATE INDEX IX_Ticket_Open_Page
ON IndexLab.Ticket
(
    TenantId,
    Priority DESC,
    CreatedAt DESC,
    TicketId DESC
)
INCLUDE (AssigneeId)
WHERE Status = 'Open';

-- (b) üldotstarbeline indeks

CREATE INDEX IX_Ticket_Status_Page
ON IndexLab.Ticket
(
    TenantId,
    Status,
    Priority DESC,
    CreatedAt DESC,
    TicketId DESC
)
INCLUDE (AssigneeId);

--1.3

-- Loome või uuendame salvestatud protseduuri
CREATE OR ALTER PROCEDURE IndexLab.GetTickets

    @TenantId int,
    @Status varchar(12),
    @LastPriority tinyint = NULL,
    @LastCreatedAt datetime2(3) = NULL,
    @LastTicketId bigint = NULL

AS
BEGIN
    SET NOCOUNT ON;

    -- Kui otsime avatud pileteid, kasutame filtered index'ile sobivat päringut
    IF @Status = 'Open'
    BEGIN

        SELECT TOP (40)
            TicketId, TenantId, Status,
            Priority, CreatedAt, AssigneeId
        FROM IndexLab.Ticket
        WHERE TenantId = @TenantId
          AND Status = 'Open'

          -- Järgmise lehe tingimused
          AND
          (
              @LastTicketId IS NULL
              OR Priority < @LastPriority
              OR (Priority = @LastPriority
                  AND CreatedAt < @LastCreatedAt)
              OR (Priority = @LastPriority
                  AND CreatedAt = @LastCreatedAt
                  AND TicketId < @LastTicketId)
          )

        -- Määrame piletite järjestuse
        ORDER BY Priority DESC, CreatedAt DESC, TicketId DESC

        -- Koostame päringu jaoks uue täitmiskava
        OPTION (RECOMPILE);
    END

    -- Kui staatus pole Open, kasutame üldotstarbelist päringut
    ELSE
    BEGIN
        SELECT TOP (40)
            TicketId, TenantId, Status,
            Priority, CreatedAt, AssigneeId
        FROM IndexLab.Ticket

        -- Filtreerime rentniku ja etteantud staatuse järgi
        WHERE TenantId = @TenantId
          AND Status = @Status
          AND
          (
              @LastTicketId IS NULL
              OR Priority < @LastPriority
              OR (Priority = @LastPriority
                  AND CreatedAt < @LastCreatedAt)
              OR (Priority = @LastPriority
                  AND CreatedAt = @LastCreatedAt
                  AND TicketId < @LastTicketId)
          )
        ORDER BY Priority DESC, CreatedAt DESC, TicketId DESC
        OPTION (RECOMPILE);
    END
END;

-- Esimese lehe kuvamine
EXEC IndexLab.GetTickets
    @TenantId = 1,
    @Status = 'Open';


--1.4

DECLARE @PageNo int = 200;

SELECT
    TicketId, TenantId, Status,
    Priority, CreatedAt, AssigneeId
FROM IndexLab.Ticket
WHERE TenantId = 1
  AND Status = 'Open'
ORDER BY Priority DESC, CreatedAt DESC, TicketId DESC
OFFSET (@PageNo - 1) * 40 ROWS
FETCH NEXT 40 ROWS ONLY;

------------------------------------------------

DECLARE @LastPriority tinyint = 2;
DECLARE @LastCreatedAt datetime2(3) = '2024-12-15 10:30:00';
DECLARE @LastTicketId bigint = 1250;

SELECT TOP (40)
    TicketId, TenantId, Status,
    Priority, CreatedAt, AssigneeId
FROM IndexLab.Ticket
WHERE TenantId = 1
  AND Status = 'Open'
  AND
  (
      Priority < @LastPriority
      OR (Priority = @LastPriority
          AND CreatedAt < @LastCreatedAt)
      OR (Priority = @LastPriority
          AND CreatedAt = @LastCreatedAt
          AND TicketId < @LastTicketId)
  )
ORDER BY Priority DESC, CreatedAt DESC, TicketId DESC;

