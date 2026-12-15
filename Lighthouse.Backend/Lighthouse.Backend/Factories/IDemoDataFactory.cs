﻿using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Factories
{
    public interface IDemoDataFactory
    {
        WorkTrackingSystemConnection CreateDemoWorkTrackingSystemConnection();

        Team CreateDemoTeam(string name);

        Portfolio CreateDemoProject(string name);

        /// <summary>An upper unit placed on the given level, reading the items of its own demo file.</summary>
        Portfolio CreateDemoTopLevelUnit(string name, LevelId level);

        /// <summary>The refinement settings a demo Team starts with, or null for a Team that does not refine.</summary>
        Models.Refinement.RefinementSettings? CreateDemoRefinementSettings(string teamName);
    }
}
