/****** Object:  Table [dbo].[ChartZones]    Script Date: 7/4/2020 3:19:29 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[ChartZones](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[UserId] [nvarchar](20) NOT NULL,
	[Symbol] [nvarchar](10) NOT NULL,
	[Active] [bit] NOT NULL,
	[BuyZoneProximal] [money] NOT NULL,
	[BuyZoneDistal] [money] NOT NULL,
	[SellZoneProximal] [money] NOT NULL,
	[SellZoneDistal] [money] NOT NULL,
	[ConfirmationEntry] [nvarchar](10) NULL,
	[OverrideRewardRisk] [nvarchar](10) NULL,	
	[LastUpdated] [datetimeoffset](7) NULL,	
 CONSTRAINT [PK_ChartZones] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_OrderStatus_UserId_Symbol]    Script Date: 7/5/2020 10:57:56 AM ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_ChartZones_UserId_Symbol] ON [dbo].[ChartZones]
(
	[UserId] ASC,
	[Symbol] ASC
)WITH (STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF) ON [PRIMARY]
GO
ALTER TABLE [dbo].[ChartZones] ADD  DEFAULT (('user1')) FOR [UserId]
GO
ALTER TABLE [dbo].[ChartZones] ADD  DEFAULT ((1)) FOR [Active]
GO
/****** Object:  Trigger [dbo].[trgUpdateOrderStatus]    Script Date: 7/5/2020 10:57:56 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TRIGGER [dbo].[trgUpsertChartZoneStatus]
ON [dbo].[ChartZones]
AFTER INSERT, UPDATE
AS
  BEGIN
    IF @@ROWCOUNT = 0 RETURN;
    IF TRIGGER_NESTLEVEL(object_ID('trgUpsertChartZoneStatus')) > 1  RETURN;
    SET NOCOUNT  ON;    

    UPDATE [dbo].[ChartZones]
    SET [LastUpdated] = GETUTCDATE()
    FROM [dbo].[ChartZones] cz
        INNER JOIN INSERTED new
        ON cz.Id = new.Id

	-- Insert new or reset the corresponding ChartZoneStatus row when one of these columns are updated
	IF (UPDATE([Active]) OR UPDATE([BuyZoneProximal]) OR UPDATE([BuyZoneDistal]) OR UPDATE([SellZoneProximal]) 
		OR UPDATE([SellZoneDistal]) OR UPDATE([ConfirmationEntry]) OR UPDATE([OverrideRewardRisk]))
	BEGIN
		DECLARE @userId varchar(20);
		DECLARE @symbol varchar(10);

		SELECT @userId = 
			(SELECT cz.[UserId] FROM [dbo].[ChartZones] cz
			 INNER JOIN INSERTED new
			 ON cz.Id = new.Id)

		SELECT @symbol = 
			(SELECT cz.[Symbol] FROM [dbo].[ChartZones] cz
			 INNER JOIN INSERTED new
			 ON cz.Id = new.Id)

		IF EXISTS 
		(
			SELECT [Id] FROM [ChartZoneStatus]
			WHERE [UserId] = @userId AND [Symbol] = @symbol
		)
		BEGIN
			UPDATE [dbo].[ChartZoneStatus] SET [OrderSent] = 0, [OrderSent_Sim] = 0, [ConfirmationEntrySent] = 0, [ConfirmationEntrySent_Sim] = 0
			WHERE [UserId] = @userId AND [Symbol] = @symbol
		END
		ELSE
		BEGIN
			INSERT INTO [dbo].[ChartZoneStatus] ([UserId], [Symbol])			
			VALUES (@userId, @symbol)
		END	
	END
  END
GO
ALTER TABLE [dbo].[ChartZones] ENABLE TRIGGER [trgUpsertChartZoneStatus]
GO
/****** Object:  Trigger [dbo].[trgDeleteChartZoneStatus]    Script Date: 7/5/2020 10:57:56 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TRIGGER [dbo].[trgDeleteChartZoneStatus]
ON [dbo].[ChartZones]
AFTER DELETE
AS
  BEGIN
	IF @@ROWCOUNT = 0 RETURN;
    IF TRIGGER_NESTLEVEL(object_ID('trgDeleteChartZoneStatus')) > 1  RETURN;
    SET NOCOUNT  ON;    

    DELETE FROM [dbo].[ChartZoneStatus]
    WHERE [UserId] IN (SELECT [UserId] FROM DELETED) 
	AND [Symbol] IN (SELECT [Symbol] FROM DELETED)
  END
GO
ALTER TABLE [dbo].[ChartZones] ENABLE TRIGGER [trgDeleteChartZoneStatus]
GO
/****** Object:  Table [dbo].[ChartZoneStatus]    Script Date: 7/4/2020 3:19:29 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[ChartZoneStatus](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[UserId] [nvarchar](20) NOT NULL,
	[Symbol] [nvarchar](10) NOT NULL,	
	[OrderSent] [int] NOT NULL,
	[OrderSent_Sim] [int] NOT NULL,
	[ConfirmationEntrySent] [int] NOT NULL,
	[ConfirmationEntrySent_Sim] [int] NOT NULL,
	[LastZoneAlert] [datetimeoffset](7) NULL,
	[LastFilledDate] [datetimeoffset](7) NULL,
	[LastUpdated] [datetimeoffset](7) NULL,	
 CONSTRAINT [PK_ChartZoneStatus] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_OrderStatus_UserId_Symbol]    Script Date: 7/5/2020 10:57:56 AM ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_ChartZoneStatus_UserId_Symbol] ON [dbo].[ChartZoneStatus]
(
	[UserId] ASC,
	[Symbol] ASC
)WITH (STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF) ON [PRIMARY]
GO
ALTER TABLE [dbo].[ChartZoneStatus] ADD  DEFAULT ((0)) FOR [OrderSent]
GO
ALTER TABLE [dbo].[ChartZoneStatus] ADD  DEFAULT ((0)) FOR [OrderSent_Sim]
GO
ALTER TABLE [dbo].[ChartZoneStatus] ADD  DEFAULT ((0)) FOR [ConfirmationEntrySent]
GO
ALTER TABLE [dbo].[ChartZoneStatus] ADD  DEFAULT ((0)) FOR [ConfirmationEntrySent_Sim]
GO
/****** Object:  Trigger [dbo].[trgUpdateOrderStatus]    Script Date: 7/5/2020 10:57:56 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TRIGGER [dbo].[trgUpdateChartZoneStatus]
ON [dbo].[ChartZoneStatus]
AFTER INSERT, UPDATE
AS
  BEGIN
    IF @@ROWCOUNT = 0 RETURN;
    IF TRIGGER_NESTLEVEL(object_ID('trgUpdateChartZoneStatus')) > 1  RETURN;
    SET NOCOUNT  ON;    

    UPDATE [dbo].[ChartZoneStatus]
    SET [LastUpdated] = GETUTCDATE()
    FROM [dbo].[ChartZoneStatus] czs
        INNER JOIN INSERTED new
        ON czs.Id = new.Id
  END
GO
ALTER TABLE [dbo].[ChartZoneStatus] ENABLE TRIGGER [trgUpdateChartZoneStatus]
GO
/****** Object:  Table [dbo].[FearGreedIndex]    Script Date: 7/4/2020 3:19:29 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[FearGreedIndex](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[Date] [datetimeoffset](7) NOT NULL,
	[Index] [smallint] NOT NULL
 CONSTRAINT [PK_FearGreedIndex] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
ALTER TABLE [dbo].[FearGreedIndex] ADD  DEFAULT ((GETUTCDATE())) FOR [Date]
GO