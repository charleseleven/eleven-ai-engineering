-- Lab 1 — Similaridade de cosseno: C# × SQL Server
-- Agora no SQL Server 2025:

DECLARE @a VECTOR(3) = '[1,2,3]';
DECLARE @b VECTOR(3) = '[2,4,6]';
DECLARE @c VECTOR(3) = '[3,-1,0]';

SELECT
  VECTOR_DISTANCE('cosine', @a, @b)    AS dist_ab,  -- ~0      (mais parecido)
  VECTOR_DISTANCE('cosine', @a, @c)    AS dist_ac,  -- ~0,9155 (menos parecido)
  VECTOR_DISTANCE('euclidean', @a, @b) AS eucl_ab,  -- 3,7417  (magnitude importa!)
  VECTOR_DISTANCE('dot', @a, @b)       AS dot_ab;   -- produto escalar negativo (Verifique a convenção na doc)
