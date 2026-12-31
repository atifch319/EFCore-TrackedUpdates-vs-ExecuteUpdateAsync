-- Api=Reader; DurationMs=24.812
-- Parameters: @clinicId=10, @cutoff=12/1/2026 12:00:00 AM
SELECT [a].[AppointmentId], [a].[AppointmentDate], [a].[AppointmentStatus], [a].[AppointmentTypeId], [a].[ClinicId], [a].[CreatedAtUtc], [a].[IsDeleted], [a].[Notes], [a].[PatientId], [a].[ProviderId], [a].[RowVersion], [a].[UpdatedAtUtc], [a].[VisitReason]
FROM [Scheduling].[Appointments] AS [a]
WHERE [a].[IsDeleted] = CAST(0 AS bit) AND [a].[ClinicId] = @clinicId AND [a].[AppointmentStatus] = 1 AND [a].[AppointmentDate] < @cutoff AND [a].[IsDeleted] = CAST(0 AS bit)

-- Api=Reader; DurationMs=25.366
-- Parameters: @p2=1, @p0=5, @p3=System.Byte[], @p1=12/15/2026 12:00:00 PM, @p6=2, @p4=5, @p7=System.Byte[], @p5=12/15/2026 12:00:00 PM, @p10=3, @p8=5, @p11=System.Byte[], @p9=12/15/2026 12:00:00 PM, @p14=4, @p12=5, @p15=System.Byte[], @p13=12/15/2026 12:00:00 PM, @p18=5, @p16=5, @p19=System.Byte[], @p17=12/15/2026 12:00:00 PM, @p22=6, @p20=5, @p23=System.Byte[], @p21=12/15/2026 12:00:00 PM, @p26=7, @p24=5, @p27=System.Byte[], @p25=12/15/2026 12:00:00 PM, @p30=8, @p28=5, @p31=System.Byte[], @p29=12/15/2026 12:00:00 PM, @p34=9, @p32=5, @p35=System.Byte[], @p33=12/15/2026 12:00:00 PM, @p38=10, @p36=5, @p39=System.Byte[], @p37=12/15/2026 12:00:00 PM, @p42=11, @p40=5, @p43=System.Byte[], @p41=12/15/2026 12:00:00 PM, @p46=12, @p44=5, @p47=System.Byte[], @p45=12/15/2026 12:00:00 PM, @p50=13, @p48=5, @p51=System.Byte[], @p49=12/15/2026 12:00:00 PM, @p54=14, @p52=5, @p55=System.Byte[], @p53=12/15/2026 12:00:00 PM, @p58=15, @p56=5, @p59=System.Byte[], @p57=12/15/2026 12:00:00 PM, @p62=16, @p60=5, @p63=System.Byte[], @p61=12/15/2026 12:00:00 PM, @p66=18, @p64=5, @p67=System.Byte[], @p65=12/15/2026 12:00:00 PM, @p70=19, @p68=5, @p71=System.Byte[], @p69=12/15/2026 12:00:00 PM, @p74=20, @p72=5, @p75=System.Byte[], @p73=12/15/2026 12:00:00 PM, @p78=21, @p76=5, @p79=System.Byte[], @p77=12/15/2026 12:00:00 PM, @p82=22, @p80=5, @p83=System.Byte[], @p81=12/15/2026 12:00:00 PM, @p86=23, @p84=5, @p87=System.Byte[], @p85=12/15/2026 12:00:00 PM, @p90=24, @p88=5, @p91=System.Byte[], @p89=12/15/2026 12:00:00 PM, @p94=25, @p92=5, @p95=System.Byte[], @p93=12/15/2026 12:00:00 PM, @p98=26, @p96=5, @p99=System.Byte[], @p97=12/15/2026 12:00:00 PM, @p102=27, @p100=5, @p103=System.Byte[], @p101=12/15/2026 12:00:00 PM, @p106=28, @p104=5, @p107=System.Byte[], @p105=12/15/2026 12:00:00 PM, @p110=29, @p108=5, @p111=System.Byte[], @p109=12/15/2026 12:00:00 PM, @p114=30, @p112=5, @p115=System.Byte[], @p113=12/15/2026 12:00:00 PM, @p118=31, @p116=5, @p119=System.Byte[], @p117=12/15/2026 12:00:00 PM, @p122=32, @p120=5, @p123=System.Byte[], @p121=12/15/2026 12:00:00 PM, @p126=33, @p124=5, @p127=System.Byte[], @p125=12/15/2026 12:00:00 PM, @p130=34, @p128=5, @p131=System.Byte[], @p129=12/15/2026 12:00:00 PM, @p134=35, @p132=5, @p135=System.Byte[], @p133=12/15/2026 12:00:00 PM, @p138=36, @p136=5, @p139=System.Byte[], @p137=12/15/2026 12:00:00 PM, @p142=38, @p140=5, @p143=System.Byte[], @p141=12/15/2026 12:00:00 PM, @p146=39, @p144=5, @p147=System.Byte[], @p145=12/15/2026 12:00:00 PM, @p150=40, @p148=5, @p151=System.Byte[], @p149=12/15/2026 12:00:00 PM, @p154=41, @p152=5, @p155=System.Byte[], @p153=12/15/2026 12:00:00 PM, @p158=42, @p156=5, @p159=System.Byte[], @p157=12/15/2026 12:00:00 PM, @p162=43, @p160=5, @p163=System.Byte[], @p161=12/15/2026 12:00:00 PM, @p166=44, @p164=5, @p167=System.Byte[], @p165=12/15/2026 12:00:00 PM
SET NOCOUNT ON;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p0, [UpdatedAtUtc] = @p1
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p2 AND [RowVersion] = @p3;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p4, [UpdatedAtUtc] = @p5
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p6 AND [RowVersion] = @p7;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p8, [UpdatedAtUtc] = @p9
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p10 AND [RowVersion] = @p11;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p12, [UpdatedAtUtc] = @p13
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p14 AND [RowVersion] = @p15;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p16, [UpdatedAtUtc] = @p17
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p18 AND [RowVersion] = @p19;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p20, [UpdatedAtUtc] = @p21
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p22 AND [RowVersion] = @p23;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p24, [UpdatedAtUtc] = @p25
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p26 AND [RowVersion] = @p27;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p28, [UpdatedAtUtc] = @p29
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p30 AND [RowVersion] = @p31;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p32, [UpdatedAtUtc] = @p33
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p34 AND [RowVersion] = @p35;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p36, [UpdatedAtUtc] = @p37
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p38 AND [RowVersion] = @p39;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p40, [UpdatedAtUtc] = @p41
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p42 AND [RowVersion] = @p43;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p44, [UpdatedAtUtc] = @p45
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p46 AND [RowVersion] = @p47;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p48, [UpdatedAtUtc] = @p49
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p50 AND [RowVersion] = @p51;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p52, [UpdatedAtUtc] = @p53
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p54 AND [RowVersion] = @p55;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p56, [UpdatedAtUtc] = @p57
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p58 AND [RowVersion] = @p59;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p60, [UpdatedAtUtc] = @p61
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p62 AND [RowVersion] = @p63;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p64, [UpdatedAtUtc] = @p65
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p66 AND [RowVersion] = @p67;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p68, [UpdatedAtUtc] = @p69
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p70 AND [RowVersion] = @p71;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p72, [UpdatedAtUtc] = @p73
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p74 AND [RowVersion] = @p75;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p76, [UpdatedAtUtc] = @p77
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p78 AND [RowVersion] = @p79;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p80, [UpdatedAtUtc] = @p81
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p82 AND [RowVersion] = @p83;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p84, [UpdatedAtUtc] = @p85
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p86 AND [RowVersion] = @p87;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p88, [UpdatedAtUtc] = @p89
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p90 AND [RowVersion] = @p91;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p92, [UpdatedAtUtc] = @p93
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p94 AND [RowVersion] = @p95;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p96, [UpdatedAtUtc] = @p97
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p98 AND [RowVersion] = @p99;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p100, [UpdatedAtUtc] = @p101
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p102 AND [RowVersion] = @p103;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p104, [UpdatedAtUtc] = @p105
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p106 AND [RowVersion] = @p107;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p108, [UpdatedAtUtc] = @p109
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p110 AND [RowVersion] = @p111;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p112, [UpdatedAtUtc] = @p113
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p114 AND [RowVersion] = @p115;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p116, [UpdatedAtUtc] = @p117
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p118 AND [RowVersion] = @p119;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p120, [UpdatedAtUtc] = @p121
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p122 AND [RowVersion] = @p123;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p124, [UpdatedAtUtc] = @p125
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p126 AND [RowVersion] = @p127;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p128, [UpdatedAtUtc] = @p129
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p130 AND [RowVersion] = @p131;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p132, [UpdatedAtUtc] = @p133
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p134 AND [RowVersion] = @p135;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p136, [UpdatedAtUtc] = @p137
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p138 AND [RowVersion] = @p139;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p140, [UpdatedAtUtc] = @p141
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p142 AND [RowVersion] = @p143;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p144, [UpdatedAtUtc] = @p145
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p146 AND [RowVersion] = @p147;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p148, [UpdatedAtUtc] = @p149
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p150 AND [RowVersion] = @p151;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p152, [UpdatedAtUtc] = @p153
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p154 AND [RowVersion] = @p155;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p156, [UpdatedAtUtc] = @p157
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p158 AND [RowVersion] = @p159;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p160, [UpdatedAtUtc] = @p161
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p162 AND [RowVersion] = @p163;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p164, [UpdatedAtUtc] = @p165
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p166 AND [RowVersion] = @p167;


-- Api=Reader; DurationMs=9.887
-- Parameters: @p2=45, @p0=5, @p3=System.Byte[], @p1=12/15/2026 12:00:00 PM, @p6=46, @p4=5, @p7=System.Byte[], @p5=12/15/2026 12:00:00 PM, @p10=47, @p8=5, @p11=System.Byte[], @p9=12/15/2026 12:00:00 PM, @p14=48, @p12=5, @p15=System.Byte[], @p13=12/15/2026 12:00:00 PM, @p18=49, @p16=5, @p19=System.Byte[], @p17=12/15/2026 12:00:00 PM, @p22=50, @p20=5, @p23=System.Byte[], @p21=12/15/2026 12:00:00 PM, @p26=51, @p24=5, @p27=System.Byte[], @p25=12/15/2026 12:00:00 PM, @p30=52, @p28=5, @p31=System.Byte[], @p29=12/15/2026 12:00:00 PM, @p34=53, @p32=5, @p35=System.Byte[], @p33=12/15/2026 12:00:00 PM, @p38=54, @p36=5, @p39=System.Byte[], @p37=12/15/2026 12:00:00 PM, @p42=55, @p40=5, @p43=System.Byte[], @p41=12/15/2026 12:00:00 PM, @p46=56, @p44=5, @p47=System.Byte[], @p45=12/15/2026 12:00:00 PM, @p50=57, @p48=5, @p51=System.Byte[], @p49=12/15/2026 12:00:00 PM, @p54=58, @p52=5, @p55=System.Byte[], @p53=12/15/2026 12:00:00 PM, @p58=59, @p56=5, @p59=System.Byte[], @p57=12/15/2026 12:00:00 PM, @p62=60, @p60=5, @p63=System.Byte[], @p61=12/15/2026 12:00:00 PM, @p66=61, @p64=5, @p67=System.Byte[], @p65=12/15/2026 12:00:00 PM, @p70=62, @p68=5, @p71=System.Byte[], @p69=12/15/2026 12:00:00 PM, @p74=63, @p72=5, @p75=System.Byte[], @p73=12/15/2026 12:00:00 PM, @p78=64, @p76=5, @p79=System.Byte[], @p77=12/15/2026 12:00:00 PM, @p82=65, @p80=5, @p83=System.Byte[], @p81=12/15/2026 12:00:00 PM, @p86=66, @p84=5, @p87=System.Byte[], @p85=12/15/2026 12:00:00 PM, @p90=67, @p88=5, @p91=System.Byte[], @p89=12/15/2026 12:00:00 PM, @p94=68, @p92=5, @p95=System.Byte[], @p93=12/15/2026 12:00:00 PM, @p98=69, @p96=5, @p99=System.Byte[], @p97=12/15/2026 12:00:00 PM, @p102=70, @p100=5, @p103=System.Byte[], @p101=12/15/2026 12:00:00 PM, @p106=71, @p104=5, @p107=System.Byte[], @p105=12/15/2026 12:00:00 PM, @p110=72, @p108=5, @p111=System.Byte[], @p109=12/15/2026 12:00:00 PM, @p114=73, @p112=5, @p115=System.Byte[], @p113=12/15/2026 12:00:00 PM, @p118=74, @p116=5, @p119=System.Byte[], @p117=12/15/2026 12:00:00 PM, @p122=75, @p120=5, @p123=System.Byte[], @p121=12/15/2026 12:00:00 PM, @p126=76, @p124=5, @p127=System.Byte[], @p125=12/15/2026 12:00:00 PM, @p130=78, @p128=5, @p131=System.Byte[], @p129=12/15/2026 12:00:00 PM, @p134=79, @p132=5, @p135=System.Byte[], @p133=12/15/2026 12:00:00 PM, @p138=80, @p136=5, @p139=System.Byte[], @p137=12/15/2026 12:00:00 PM, @p142=81, @p140=5, @p143=System.Byte[], @p141=12/15/2026 12:00:00 PM, @p146=82, @p144=5, @p147=System.Byte[], @p145=12/15/2026 12:00:00 PM, @p150=83, @p148=5, @p151=System.Byte[], @p149=12/15/2026 12:00:00 PM, @p154=84, @p152=5, @p155=System.Byte[], @p153=12/15/2026 12:00:00 PM, @p158=85, @p156=5, @p159=System.Byte[], @p157=12/15/2026 12:00:00 PM, @p162=86, @p160=5, @p163=System.Byte[], @p161=12/15/2026 12:00:00 PM, @p166=87, @p164=5, @p167=System.Byte[], @p165=12/15/2026 12:00:00 PM
SET NOCOUNT ON;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p0, [UpdatedAtUtc] = @p1
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p2 AND [RowVersion] = @p3;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p4, [UpdatedAtUtc] = @p5
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p6 AND [RowVersion] = @p7;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p8, [UpdatedAtUtc] = @p9
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p10 AND [RowVersion] = @p11;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p12, [UpdatedAtUtc] = @p13
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p14 AND [RowVersion] = @p15;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p16, [UpdatedAtUtc] = @p17
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p18 AND [RowVersion] = @p19;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p20, [UpdatedAtUtc] = @p21
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p22 AND [RowVersion] = @p23;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p24, [UpdatedAtUtc] = @p25
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p26 AND [RowVersion] = @p27;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p28, [UpdatedAtUtc] = @p29
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p30 AND [RowVersion] = @p31;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p32, [UpdatedAtUtc] = @p33
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p34 AND [RowVersion] = @p35;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p36, [UpdatedAtUtc] = @p37
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p38 AND [RowVersion] = @p39;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p40, [UpdatedAtUtc] = @p41
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p42 AND [RowVersion] = @p43;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p44, [UpdatedAtUtc] = @p45
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p46 AND [RowVersion] = @p47;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p48, [UpdatedAtUtc] = @p49
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p50 AND [RowVersion] = @p51;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p52, [UpdatedAtUtc] = @p53
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p54 AND [RowVersion] = @p55;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p56, [UpdatedAtUtc] = @p57
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p58 AND [RowVersion] = @p59;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p60, [UpdatedAtUtc] = @p61
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p62 AND [RowVersion] = @p63;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p64, [UpdatedAtUtc] = @p65
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p66 AND [RowVersion] = @p67;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p68, [UpdatedAtUtc] = @p69
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p70 AND [RowVersion] = @p71;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p72, [UpdatedAtUtc] = @p73
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p74 AND [RowVersion] = @p75;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p76, [UpdatedAtUtc] = @p77
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p78 AND [RowVersion] = @p79;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p80, [UpdatedAtUtc] = @p81
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p82 AND [RowVersion] = @p83;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p84, [UpdatedAtUtc] = @p85
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p86 AND [RowVersion] = @p87;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p88, [UpdatedAtUtc] = @p89
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p90 AND [RowVersion] = @p91;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p92, [UpdatedAtUtc] = @p93
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p94 AND [RowVersion] = @p95;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p96, [UpdatedAtUtc] = @p97
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p98 AND [RowVersion] = @p99;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p100, [UpdatedAtUtc] = @p101
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p102 AND [RowVersion] = @p103;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p104, [UpdatedAtUtc] = @p105
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p106 AND [RowVersion] = @p107;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p108, [UpdatedAtUtc] = @p109
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p110 AND [RowVersion] = @p111;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p112, [UpdatedAtUtc] = @p113
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p114 AND [RowVersion] = @p115;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p116, [UpdatedAtUtc] = @p117
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p118 AND [RowVersion] = @p119;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p120, [UpdatedAtUtc] = @p121
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p122 AND [RowVersion] = @p123;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p124, [UpdatedAtUtc] = @p125
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p126 AND [RowVersion] = @p127;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p128, [UpdatedAtUtc] = @p129
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p130 AND [RowVersion] = @p131;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p132, [UpdatedAtUtc] = @p133
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p134 AND [RowVersion] = @p135;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p136, [UpdatedAtUtc] = @p137
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p138 AND [RowVersion] = @p139;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p140, [UpdatedAtUtc] = @p141
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p142 AND [RowVersion] = @p143;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p144, [UpdatedAtUtc] = @p145
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p146 AND [RowVersion] = @p147;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p148, [UpdatedAtUtc] = @p149
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p150 AND [RowVersion] = @p151;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p152, [UpdatedAtUtc] = @p153
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p154 AND [RowVersion] = @p155;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p156, [UpdatedAtUtc] = @p157
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p158 AND [RowVersion] = @p159;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p160, [UpdatedAtUtc] = @p161
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p162 AND [RowVersion] = @p163;
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p164, [UpdatedAtUtc] = @p165
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p166 AND [RowVersion] = @p167;
