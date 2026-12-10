using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace AgricultureEstate.Application.Multiplayer
{
    /// <summary>
    /// Turns <see cref="EstateRequest"/> and <see cref="EstateUpdate"/> into bytes for the Coop network and
    /// back. The Coop adapter only carries the bytes, so the protocol stays here, testable without Coop.
    /// </summary>
    /// <remarks>
    /// Every message starts with a format version; a peer with another AgricultureEstate version refuses
    /// it instead of misreading it. Decoding never trusts sizes from the wire: strings and lists are
    /// capped, and anything malformed throws <see cref="FormatException"/>.
    /// </remarks>
    public static class EstateMessageCodec
    {
        /// <summary>The wire format version; bump on any change to the layout.</summary>
        public const byte FormatVersion = 2;

        private const byte RequestTag = 1;
        private const byte UpdateTag = 2;
        private const int MaxStringLength = 512;
        private const int MaxListLength = 4096;

        /// <summary>Encodes a request.</summary>
        public static byte[] Encode(EstateRequest request)
        {
            if (request == null)
                throw new ArgumentNullException(nameof(request));
            return Write(RequestTag, writer =>
            {
                writer.Write((byte)request.Kind);
                WriteString(writer, request.SettlementId);
                writer.Write(request.Undeveloped);
                WriteString(writer, request.Project);
                writer.Write(request.Value);
                writer.Write(request.AllEstates);
                writer.Write(request.QuotedPrice ?? -1);
                WriteRoster(writer, request.OriginalPrisoners);
                WriteRoster(writer, request.StockpileItems);
                WriteRoster(writer, request.Prisoners);
            });
        }

        /// <summary>Encodes an update.</summary>
        public static byte[] Encode(EstateUpdate update)
        {
            if (update == null)
                throw new ArgumentNullException(nameof(update));
            return Write(UpdateTag, writer =>
            {
                writer.Write(update.AnsweredRequest.HasValue);
                writer.Write((byte)(update.AnsweredRequest ?? EstateRequestKind.Refresh));
                writer.Write((byte)update.Error);
                writer.Write((int)update.Result);
                writer.Write(update.Prices.PlotBuyPrice);
                writer.Write(update.Prices.PlotSellPrice);
                writer.Write(update.Prices.UndevelopedPlotBuyPrice);
                writer.Write(update.Prices.UndevelopedPlotSellPrice);
                writer.Write(update.Prices.ProjectCost);
                writer.Write(update.HasContractors);
                WriteList(writer, update.Estates, WriteEstate);
                WriteList(writer, update.Villages, WriteVillage);
                WriteList(writer, update.Notices, WriteNotice);
            });
        }

        /// <summary>Decodes a request.</summary>
        /// <exception cref="FormatException">The bytes are not a request of this format version.</exception>
        public static EstateRequest DecodeRequest(byte[] data) => Read(data, RequestTag, reader =>
        {
            var request = new EstateRequest
            {
                Kind = ReadEnum<EstateRequestKind>(reader.ReadByte()),
                SettlementId = ReadString(reader),
                Undeveloped = reader.ReadBoolean(),
                Project = ReadString(reader),
                Value = reader.ReadBoolean(),
                AllEstates = reader.ReadBoolean(),
                QuotedPrice = ReadQuote(reader),
                OriginalPrisoners = ReadRoster(reader),
                StockpileItems = ReadRoster(reader),
                Prisoners = ReadRoster(reader)
            };
            return request;
        });

        /// <summary>Decodes an update.</summary>
        /// <exception cref="FormatException">The bytes are not an update of this format version.</exception>
        public static EstateUpdate DecodeUpdate(byte[] data) => Read(data, UpdateTag, reader =>
        {
            bool answers = reader.ReadBoolean();
            EstateRequestKind kind = ReadEnum<EstateRequestKind>(reader.ReadByte());
            return new EstateUpdate
            {
                AnsweredRequest = answers ? kind : (EstateRequestKind?)null,
                Error = ReadEnum<EstateRequestError>(reader.ReadByte()),
                Result = ReadEnum<EstateCommandResult>(reader.ReadInt32()),
                Prices = new EstatePrices
                {
                    PlotBuyPrice = ReadPrice(reader),
                    PlotSellPrice = ReadPrice(reader),
                    UndevelopedPlotBuyPrice = ReadPrice(reader),
                    UndevelopedPlotSellPrice = ReadPrice(reader),
                    ProjectCost = ReadPrice(reader)
                },
                HasContractors = reader.ReadBoolean(),
                Estates = ReadList(reader, ReadEstate),
                Villages = ReadList(reader, ReadVillage),
                Notices = ReadList(reader, ReadNotice)
            };
        });

        private static int? ReadQuote(BinaryReader reader)
        {
            int amount = reader.ReadInt32();
            if (amount < -1)
                throw new FormatException("Estate message has an invalid price quote.");
            return amount == -1 ? (int?)null : amount;
        }

        private static int ReadPrice(BinaryReader reader)
        {
            int amount = reader.ReadInt32();
            if (amount < 0)
                throw new FormatException("Estate message has an invalid price.");
            return amount;
        }

        private static byte[] Write(byte tag, Action<BinaryWriter> body)
        {
            using var stream = new MemoryStream();
            using (var writer = new BinaryWriter(stream, Encoding.UTF8))
            {
                writer.Write(FormatVersion);
                writer.Write(tag);
                body(writer);
            }
            return stream.ToArray();
        }

        private static T Read<T>(byte[] data, byte tag, Func<BinaryReader, T> body)
        {
            if (data == null || data.Length < 2)
                throw new FormatException("Estate message is empty.");
            try
            {
                using var reader = new BinaryReader(new MemoryStream(data, writable: false), Encoding.UTF8);
                if (reader.ReadByte() != FormatVersion)
                    throw new FormatException("Estate message has another format version.");
                if (reader.ReadByte() != tag)
                    throw new FormatException("Estate message is of another kind.");
                T result = body(reader);
                if (reader.BaseStream.Position != reader.BaseStream.Length)
                    throw new FormatException("Estate message has trailing bytes.");
                return result;
            }
            catch (EndOfStreamException ex)
            {
                throw new FormatException("Estate message is truncated.", ex);
            }
            catch (IOException ex)
            {
                throw new FormatException("Estate message is malformed.", ex);
            }
        }

        private static void WriteEstate(BinaryWriter writer, OwnerEstateSnapshot estate)
        {
            WriteString(writer, estate.SettlementId);
            writer.Write(estate.OwnedPlots);
            writer.Write(estate.OwnedUndevelopedPlots);
            WriteRoster(writer, estate.Prisoners);
            WriteRoster(writer, estate.Stockpile);
            writer.Write(estate.StorageCapacity);
            writer.Write(estate.SellToMarket);
            writer.Write(estate.BuySlaves);
            writer.Write(estate.Gold);
            WriteString(writer, estate.CurrentProject);
            WriteList(writer, estate.ProjectQueue, WriteString);
            writer.Write(estate.ProjectProgress);
            writer.Write(estate.LastDayIncome);
            writer.Write(estate.LastDaySales.HasValue);
            writer.Write(estate.LastDaySales ?? 0);
        }

        private static OwnerEstateSnapshot ReadEstate(BinaryReader reader)
        {
            var estate = new OwnerEstateSnapshot
            {
                SettlementId = ReadString(reader),
                OwnedPlots = reader.ReadInt32(),
                OwnedUndevelopedPlots = reader.ReadInt32(),
                Prisoners = ReadRoster(reader),
                Stockpile = ReadRoster(reader),
                StorageCapacity = reader.ReadInt32(),
                SellToMarket = reader.ReadBoolean(),
                BuySlaves = reader.ReadBoolean(),
                Gold = reader.ReadInt32(),
                CurrentProject = ReadString(reader),
                ProjectQueue = ReadList(reader, ReadString),
                ProjectProgress = reader.ReadInt32(),
                LastDayIncome = reader.ReadInt32()
            };
            bool hasSales = reader.ReadBoolean();
            int sales = reader.ReadInt32();
            estate.LastDaySales = hasSales ? sales : (int?)null;
            return estate;
        }

        private static void WriteVillage(BinaryWriter writer, VillageEstateSnapshot village)
        {
            WriteString(writer, village.SettlementId);
            writer.Write(village.AvailablePlots);
            writer.Write(village.AvailableUndevelopedPlots);
            writer.Write(village.PatrolLevel);
            writer.Write(village.StartingDevelopedPlots);
            writer.Write(village.OtherOwnersPlots);
            writer.Write(village.OtherOwnersPatrolProjects);
        }

        private static VillageEstateSnapshot ReadVillage(BinaryReader reader) => new VillageEstateSnapshot
        {
            SettlementId = ReadString(reader),
            AvailablePlots = reader.ReadInt32(),
            AvailableUndevelopedPlots = reader.ReadInt32(),
            PatrolLevel = reader.ReadInt32(),
            StartingDevelopedPlots = reader.ReadInt32(),
            OtherOwnersPlots = reader.ReadInt32(),
            OtherOwnersPatrolProjects = reader.ReadInt32()
        };

        private static void WriteNotice(BinaryWriter writer, EstateNotice notice)
        {
            WriteString(writer, notice.Template);
            WriteList(writer, notice.Variables, (w, variable) =>
            {
                WriteString(w, variable.Key);
                WriteString(w, variable.Value);
            });
        }

        private static EstateNotice ReadNotice(BinaryReader reader)
        {
            string template = ReadString(reader);
            List<KeyValuePair<string, string>> variables = ReadList(reader,
                r => new KeyValuePair<string, string>(ReadString(r), ReadString(r)));
            return new EstateNotice(template, variables);
        }

        private static void WriteRoster(BinaryWriter writer, IReadOnlyList<RosterEntry> roster) =>
            WriteList(writer, roster, (w, entry) =>
            {
                WriteString(w, entry.Id);
                w.Write(entry.Count);
                w.Write(entry.Wounded);
            });

        private static List<RosterEntry> ReadRoster(BinaryReader reader) => ReadList(reader, r =>
        {
            string id = ReadString(r);
            int count = r.ReadInt32();
            int wounded = r.ReadInt32();
            if (count < 0 || wounded < 0 || wounded > count)
                throw new FormatException("Estate message has an invalid roster entry.");
            return new RosterEntry(id, count, wounded);
        });

        private static void WriteList<T>(BinaryWriter writer, IReadOnlyList<T>? items, Action<BinaryWriter, T> write)
        {
            int count = items?.Count ?? 0;
            if (count > MaxListLength)
                throw new ArgumentException($"Estate message lists are limited to {MaxListLength} entries.");
            writer.Write(count);
            for (int index = 0; index < count; index++)
                write(writer, items![index]);
        }

        private static List<T> ReadList<T>(BinaryReader reader, Func<BinaryReader, T> read)
        {
            int count = reader.ReadInt32();
            if (count < 0 || count > MaxListLength)
                throw new FormatException("Estate message has an invalid list length.");
            var items = new List<T>(count);
            for (int index = 0; index < count; index++)
                items.Add(read(reader));
            return items;
        }

        private static void WriteString(BinaryWriter writer, string? value)
        {
            value ??= "";
            if (value.Length > MaxStringLength)
                throw new ArgumentException($"Estate message strings are limited to {MaxStringLength} characters.");
            writer.Write(value);
        }

        private static string ReadString(BinaryReader reader)
        {
            string value = reader.ReadString();
            if (value.Length > MaxStringLength)
                throw new FormatException("Estate message has a string that is too long.");
            return value;
        }

        private static T ReadEnum<T>(int value) where T : struct, Enum
        {
            T result = (T)Enum.ToObject(typeof(T), value);
            if (!Enum.IsDefined(typeof(T), result))
                throw new FormatException($"Estate message has an unknown {typeof(T).Name}.");
            return result;
        }
    }
}
