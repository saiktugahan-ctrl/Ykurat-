-- Ykurat Motorparts: Requisition + Inventory tables and data (cleaned copy of the teammate's script).
-- Removed: CREATE DATABASE with a D:\ file path and the SQL Server 2025 database settings that fail on other laptops.
-- Run this in SSMS on an EMPTY YkuratDB, then run 02_Purchasing_tables.sql.
USE [master]
GO
IF DB_ID('YkuratDB') IS NULL CREATE DATABASE [YkuratDB]
GO
USE [YkuratDB]
GO
/****** Object:  Table [dbo].[Items]    Script Date: 12/5/2026 11:18:56 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Items](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[Name] [nvarchar](100) NOT NULL,
	[Type] [nvarchar](20) NOT NULL,
	[QuantityOnHand] [int] NOT NULL,
	[QuantityReserved] [int] NOT NULL,
	[MinimumLevel] [int] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[ReplenishmentForms]    Script Date: 12/5/2026 11:18:56 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[ReplenishmentForms](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[RequisitionId] [int] NOT NULL,
	[ItemId] [int] NOT NULL,
	[ShortageQuantity] [int] NOT NULL,
	[DateCreated] [datetime] NOT NULL,
	[Status] [nvarchar](20) NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[RequisitionItems]    Script Date: 12/5/2026 11:18:56 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[RequisitionItems](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[RequisitionId] [int] NOT NULL,
	[ItemId] [int] NOT NULL,
	[Quantity] [int] NOT NULL,
	[QuantityReserved] [int] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[Requisitions]    Script Date: 12/5/2026 11:18:56 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Requisitions](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[RequesterName] [nvarchar](100) NOT NULL,
	[Purpose] [nvarchar](200) NOT NULL,
	[DateRequested] [datetime] NOT NULL,
	[DateNeeded] [date] NOT NULL,
	[Status] [nvarchar](30) NOT NULL,
	[RejectReason] [nvarchar](200) NULL,
PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
SET IDENTITY_INSERT [dbo].[Items] ON 

INSERT [dbo].[Items] ([Id], [Name], [Type], [QuantityOnHand], [QuantityReserved], [MinimumLevel]) VALUES (1, N'Wrench set', N'Tool', 2, 0, 1)
INSERT [dbo].[Items] ([Id], [Name], [Type], [QuantityOnHand], [QuantityReserved], [MinimumLevel]) VALUES (2, N'Screwdriver set', N'Tool', 3, 0, 1)
INSERT [dbo].[Items] ([Id], [Name], [Type], [QuantityOnHand], [QuantityReserved], [MinimumLevel]) VALUES (3, N'Grease (can)', N'Supply', 4, 0, 3)
INSERT [dbo].[Items] ([Id], [Name], [Type], [QuantityOnHand], [QuantityReserved], [MinimumLevel]) VALUES (4, N'Work gloves (pair)', N'Supply', 0, 0, 4)
SET IDENTITY_INSERT [dbo].[Items] OFF
GO
SET IDENTITY_INSERT [dbo].[ReplenishmentForms] ON 

INSERT [dbo].[ReplenishmentForms] ([Id], [RequisitionId], [ItemId], [ShortageQuantity], [DateCreated], [Status]) VALUES (1, 2, 3, 1, CAST(N'2026-11-26T15:26:42.743' AS DateTime), N'Closed')
INSERT [dbo].[ReplenishmentForms] ([Id], [RequisitionId], [ItemId], [ShortageQuantity], [DateCreated], [Status]) VALUES (2, 11, 3, 1, CAST(N'2026-11-26T15:27:14.637' AS DateTime), N'Closed')
INSERT [dbo].[ReplenishmentForms] ([Id], [RequisitionId], [ItemId], [ShortageQuantity], [DateCreated], [Status]) VALUES (3, 14, 4, 3, CAST(N'2026-11-26T15:58:09.637' AS DateTime), N'Closed')
SET IDENTITY_INSERT [dbo].[ReplenishmentForms] OFF
GO
SET IDENTITY_INSERT [dbo].[RequisitionItems] ON 

INSERT [dbo].[RequisitionItems] ([Id], [RequisitionId], [ItemId], [Quantity], [QuantityReserved]) VALUES (1, 2, 4, 1, 1)
INSERT [dbo].[RequisitionItems] ([Id], [RequisitionId], [ItemId], [Quantity], [QuantityReserved]) VALUES (2, 2, 3, 1, 1)
INSERT [dbo].[RequisitionItems] ([Id], [RequisitionId], [ItemId], [Quantity], [QuantityReserved]) VALUES (3, 3, 3, 1, 0)
INSERT [dbo].[RequisitionItems] ([Id], [RequisitionId], [ItemId], [Quantity], [QuantityReserved]) VALUES (4, 3, 4, 1, 0)
INSERT [dbo].[RequisitionItems] ([Id], [RequisitionId], [ItemId], [Quantity], [QuantityReserved]) VALUES (6, 4, 3, 2, 0)
INSERT [dbo].[RequisitionItems] ([Id], [RequisitionId], [ItemId], [Quantity], [QuantityReserved]) VALUES (9, 5, 3, 2, 2)
INSERT [dbo].[RequisitionItems] ([Id], [RequisitionId], [ItemId], [Quantity], [QuantityReserved]) VALUES (10, 6, 3, 1, 0)
INSERT [dbo].[RequisitionItems] ([Id], [RequisitionId], [ItemId], [Quantity], [QuantityReserved]) VALUES (11, 6, 4, 1, 0)
INSERT [dbo].[RequisitionItems] ([Id], [RequisitionId], [ItemId], [Quantity], [QuantityReserved]) VALUES (12, 7, 4, 1, 0)
INSERT [dbo].[RequisitionItems] ([Id], [RequisitionId], [ItemId], [Quantity], [QuantityReserved]) VALUES (13, 7, 3, 1, 0)
INSERT [dbo].[RequisitionItems] ([Id], [RequisitionId], [ItemId], [Quantity], [QuantityReserved]) VALUES (14, 7, 3, 1, 0)
INSERT [dbo].[RequisitionItems] ([Id], [RequisitionId], [ItemId], [Quantity], [QuantityReserved]) VALUES (15, 7, 1, 1, 0)
INSERT [dbo].[RequisitionItems] ([Id], [RequisitionId], [ItemId], [Quantity], [QuantityReserved]) VALUES (16, 8, 3, 1, 0)
INSERT [dbo].[RequisitionItems] ([Id], [RequisitionId], [ItemId], [Quantity], [QuantityReserved]) VALUES (17, 9, 3, 1, 0)
INSERT [dbo].[RequisitionItems] ([Id], [RequisitionId], [ItemId], [Quantity], [QuantityReserved]) VALUES (18, 10, 1, 1, 1)
INSERT [dbo].[RequisitionItems] ([Id], [RequisitionId], [ItemId], [Quantity], [QuantityReserved]) VALUES (19, 11, 3, 1, 1)
INSERT [dbo].[RequisitionItems] ([Id], [RequisitionId], [ItemId], [Quantity], [QuantityReserved]) VALUES (20, 12, 2, 1, 1)
INSERT [dbo].[RequisitionItems] ([Id], [RequisitionId], [ItemId], [Quantity], [QuantityReserved]) VALUES (21, 13, 3, 2, 0)
INSERT [dbo].[RequisitionItems] ([Id], [RequisitionId], [ItemId], [Quantity], [QuantityReserved]) VALUES (22, 14, 4, 3, 3)
SET IDENTITY_INSERT [dbo].[RequisitionItems] OFF
GO
SET IDENTITY_INSERT [dbo].[Requisitions] ON 

INSERT [dbo].[Requisitions] ([Id], [RequesterName], [Purpose], [DateRequested], [DateNeeded], [Status], [RejectReason]) VALUES (2, N'Josh', N'Brake repair ', CAST(N'2026-11-23T00:36:56.407' AS DateTime), CAST(N'2026-11-24' AS Date), N'Closed', NULL)
INSERT [dbo].[Requisitions] ([Id], [RequesterName], [Purpose], [DateRequested], [DateNeeded], [Status], [RejectReason]) VALUES (3, N'Jomar', N'Test Request', CAST(N'2026-11-23T00:40:30.747' AS DateTime), CAST(N'2026-11-24' AS Date), N'Cancelled', N'Not needed')
INSERT [dbo].[Requisitions] ([Id], [RequesterName], [Purpose], [DateRequested], [DateNeeded], [Status], [RejectReason]) VALUES (4, N'Chrislyn', N'Test Request', CAST(N'2026-11-23T02:05:46.490' AS DateTime), CAST(N'2026-11-24' AS Date), N'Cancelled', N'Not needed')
INSERT [dbo].[Requisitions] ([Id], [RequesterName], [Purpose], [DateRequested], [DateNeeded], [Status], [RejectReason]) VALUES (5, N'Jethro', N'Brake repair ', CAST(N'2026-11-23T16:00:10.633' AS DateTime), CAST(N'2026-11-24' AS Date), N'Closed', NULL)
INSERT [dbo].[Requisitions] ([Id], [RequesterName], [Purpose], [DateRequested], [DateNeeded], [Status], [RejectReason]) VALUES (6, N'BABY', N'CVT CLEANING', CAST(N'2026-11-23T21:25:58.890' AS DateTime), CAST(N'2026-11-24' AS Date), N'Submitted', NULL)
INSERT [dbo].[Requisitions] ([Id], [RequesterName], [Purpose], [DateRequested], [DateNeeded], [Status], [RejectReason]) VALUES (7, N'KENNETH', N'Test Request', CAST(N'2026-11-23T21:28:52.753' AS DateTime), CAST(N'2026-11-24' AS Date), N'Submitted', NULL)
INSERT [dbo].[Requisitions] ([Id], [RequesterName], [Purpose], [DateRequested], [DateNeeded], [Status], [RejectReason]) VALUES (8, N'Josh', N'Test Request', CAST(N'2026-11-26T02:04:38.780' AS DateTime), CAST(N'2026-11-27' AS Date), N'Submitted', NULL)
INSERT [dbo].[Requisitions] ([Id], [RequesterName], [Purpose], [DateRequested], [DateNeeded], [Status], [RejectReason]) VALUES (9, N'Jomar', N'Test Request', CAST(N'2026-11-26T02:15:31.343' AS DateTime), CAST(N'2026-11-27' AS Date), N'Submitted', NULL)
INSERT [dbo].[Requisitions] ([Id], [RequesterName], [Purpose], [DateRequested], [DateNeeded], [Status], [RejectReason]) VALUES (10, N'Jethro', N'Test Request', CAST(N'2026-11-26T12:56:38.667' AS DateTime), CAST(N'2026-11-27' AS Date), N'Closed', NULL)
INSERT [dbo].[Requisitions] ([Id], [RequesterName], [Purpose], [DateRequested], [DateNeeded], [Status], [RejectReason]) VALUES (11, N'Jhon paul', N'Brake repair ', CAST(N'2026-11-26T12:59:20.070' AS DateTime), CAST(N'2026-11-27' AS Date), N'Closed', NULL)
INSERT [dbo].[Requisitions] ([Id], [RequesterName], [Purpose], [DateRequested], [DateNeeded], [Status], [RejectReason]) VALUES (12, N'Josh', N'CVT CLEANING', CAST(N'2026-11-26T14:56:19.273' AS DateTime), CAST(N'2026-11-30' AS Date), N'Closed', NULL)
INSERT [dbo].[Requisitions] ([Id], [RequesterName], [Purpose], [DateRequested], [DateNeeded], [Status], [RejectReason]) VALUES (13, N'Jomar', N'CVT CLEANING', CAST(N'2026-11-26T15:02:48.090' AS DateTime), CAST(N'2026-11-27' AS Date), N'Submitted', NULL)
INSERT [dbo].[Requisitions] ([Id], [RequesterName], [Purpose], [DateRequested], [DateNeeded], [Status], [RejectReason]) VALUES (14, N'Sam', N'Test Request', CAST(N'2026-11-26T15:57:39.470' AS DateTime), CAST(N'2026-11-28' AS Date), N'Closed', NULL)
SET IDENTITY_INSERT [dbo].[Requisitions] OFF
GO
ALTER TABLE [dbo].[Items] ADD  DEFAULT ((0)) FOR [QuantityOnHand]
GO
ALTER TABLE [dbo].[Items] ADD  DEFAULT ((0)) FOR [QuantityReserved]
GO
ALTER TABLE [dbo].[Items] ADD  DEFAULT ((0)) FOR [MinimumLevel]
GO
ALTER TABLE [dbo].[ReplenishmentForms] ADD  DEFAULT (getdate()) FOR [DateCreated]
GO
ALTER TABLE [dbo].[ReplenishmentForms] ADD  DEFAULT ('Open') FOR [Status]
GO
ALTER TABLE [dbo].[RequisitionItems] ADD  DEFAULT ((0)) FOR [QuantityReserved]
GO
ALTER TABLE [dbo].[Requisitions] ADD  DEFAULT (getdate()) FOR [DateRequested]
GO
ALTER TABLE [dbo].[Requisitions] ADD  DEFAULT ('Pending') FOR [Status]
GO
ALTER TABLE [dbo].[ReplenishmentForms]  WITH CHECK ADD  CONSTRAINT [FK_RepF_Items] FOREIGN KEY([ItemId])
REFERENCES [dbo].[Items] ([Id])
GO
ALTER TABLE [dbo].[ReplenishmentForms] CHECK CONSTRAINT [FK_RepF_Items]
GO
ALTER TABLE [dbo].[ReplenishmentForms]  WITH CHECK ADD  CONSTRAINT [FK_RepF_Requisitions] FOREIGN KEY([RequisitionId])
REFERENCES [dbo].[Requisitions] ([Id])
GO
ALTER TABLE [dbo].[ReplenishmentForms] CHECK CONSTRAINT [FK_RepF_Requisitions]
GO
ALTER TABLE [dbo].[RequisitionItems]  WITH CHECK ADD  CONSTRAINT [FK_RequisitionItems_Items] FOREIGN KEY([ItemId])
REFERENCES [dbo].[Items] ([Id])
GO
ALTER TABLE [dbo].[RequisitionItems] CHECK CONSTRAINT [FK_RequisitionItems_Items]
GO
ALTER TABLE [dbo].[RequisitionItems]  WITH CHECK ADD  CONSTRAINT [FK_RequisitionItems_Requisitions] FOREIGN KEY([RequisitionId])
REFERENCES [dbo].[Requisitions] ([Id])
GO
ALTER TABLE [dbo].[RequisitionItems] CHECK CONSTRAINT [FK_RequisitionItems_Requisitions]
GO
