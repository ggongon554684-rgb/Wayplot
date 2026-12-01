-- Read-only diagnostic for the direction rollout. Run against one tenant database.
-- Nothing here writes; the counts show how many existing interactions would keep counting as
-- replies under the legacy rule (Direction = 'Unknown').
SELECT Channel,
       Direction,
       COUNT(*) AS Interactions
FROM Interactions
GROUP BY Channel, Direction
ORDER BY Channel, Direction;
