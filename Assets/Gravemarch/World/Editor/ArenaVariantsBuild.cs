namespace Gravemarch.WorldEditor
{
    public static class ArenaVariantsBuild
    {
        public static void RunAll()
        {
            VariantsHarrowFenVesper.Build();
            VariantsHeathTerraceRime.Build();
            VariantsCinderwickScorch.Build();
            VariantsDemonSeats.Build();
        }

        public static void ShotsAll()
        {
            VariantsHarrowFenVesper.Shots();
            VariantsHeathTerraceRime.Shots();
            VariantsCinderwickScorch.Shots();
            VariantsDemonSeats.Shots();
        }
    }
}
