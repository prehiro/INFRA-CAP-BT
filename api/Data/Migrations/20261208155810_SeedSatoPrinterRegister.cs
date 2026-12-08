using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class SeedSatoPrinterRegister : Migration
    {
        /// <inheritdoc />
        /// <summary>
        /// The register's starting contents, transcribed from HIRO's sheet
        /// (reff/IMG_20261207_160417.jpg): Model | SN | Location | PIC, 16 printers.
        ///
        /// WHY AS DATA AND NOT A TYPED SEEDER: same reason as SeedUpsRegister - the office server has
        /// its own database, so the rows have to arrive through a migration for both machines to end
        /// up with the same register. The guard makes it a one-time fill: a database where the
        /// register has already been edited is left as it is.
        /// </summary>
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF NOT EXISTS (SELECT 1 FROM [SatoPrinters])
                BEGIN
                    INSERT INTO [SatoPrinters] ([Model], [SerialNumber], [Location], [Pic], [CreatedAt]) VALUES
                    (N'CL4NX 305dpi',       N'CH101611', N'X-RAY Room QC B1',     N'Eko Sumaryanto',   SYSUTCDATETIME()),
                    (N'CL4NX 305dpi',       N'DE102997', N'Shiftleader B1',       N'Budianto Situmeang', SYSUTCDATETIME()),
                    (N'CT4-LX 203dpi',      N'HE218508', N'Molding',              N'Pardianto',        SYSUTCDATETIME()),
                    (N'CL4NX Plus 305dpi',  N'FE100245', N'Shiftleader B2',       N'Pardianto',        SYSUTCDATETIME()),
                    (N'CL4NX 305dpi',       N'6D030365', N'Packing Line 1 PC 1',  N'Tria',             SYSUTCDATETIME()),
                    (N'CL4NX Plus 305dpi',  N'GM104067', N'Packing Line 1 PC 2',  N'Tria',             SYSUTCDATETIME()),
                    (N'CL4NX Plus 305dpi',  N'FE100226', N'Packing Line 1 PC 3',  N'Tria',             SYSUTCDATETIME()),
                    (N'CL4NX 305dpi',       N'DE103009', N'Packing Line 2 PC 1',  N'Tria',             SYSUTCDATETIME()),
                    (N'CL4NX 305dpi',       N'CH101608', N'Packing Line 2 PC 2',  N'Tria',             SYSUTCDATETIME()),
                    (N'CL4NX 203dpi',       N'6D030363', N'Packing Line 2 PC 3',  N'Tria',             SYSUTCDATETIME()),
                    (N'CL4NX Plus 305dpi',  N'JL101090', N'Packing Line 3 PC 1',  N'Tria',             SYSUTCDATETIME()),
                    (N'CL4NX 305dpi',       N'6C031184', N'Packing Line 3 PC 2',  N'Tria',             SYSUTCDATETIME()),
                    (N'CL4NX 305dpi',       N'BM102555', N'Packing Line 3 PC 3',  N'Tria',             SYSUTCDATETIME()),
                    (N'CL4NX 305dpi',       N'CF101323', N'Sparepart Store',      N'Agung',            SYSUTCDATETIME()),
                    (N'CL4NX 305dpi',       N'BM102544', N'Store B2',             N'Mey / Fandi',      SYSUTCDATETIME()),
                    (N'CT4-LX 203dpi',      N'HE218506', N'Store B2',             N'Mey / Fandi',      SYSUTCDATETIME());
                END
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
