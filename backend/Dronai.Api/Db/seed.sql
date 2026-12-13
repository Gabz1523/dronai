-- Dronų lenktynių informacinės sistemos demonstraciniai duomenys.
-- Visų demonstracinių naudotojų slaptažodis: Dronai2026!  (maiša – ASP.NET Core Identity PasswordHasher V3)
-- Artėjančių ir neseniai vykusių lenktynių, rezervacijų bei priminimų datos skaičiuojamos nuo šiandienos,
-- kad kiekvieno panaudojimo atvejo demonstracija visada turėtų aktualių duomenų.

-- ---------------------------------------------------------------- Naudotojai ir vaidmenys
INSERT INTO prisijunges_naudotojas (id, el_pastas, vardas, pavarde, telefonas, registracijos_data, aktyvus, slaptazodzio_hash, naujienlaiskio_prenumerata) VALUES
 (1,  'lukas@motorudumas.lt',      'Lukas',   'Petrauskas',    '+37061100001', '2025-09-12', TRUE, 'AQAAAAIAAYagAAAAEKd28udn+4aXV+ZKad7cUl1BA53nLRZvMtQFXFLtthgA716EFIpQOOKvHSf3L0GaDA==',  TRUE),
 (2,  'mantas@motorudumas.lt',     'Mantas',  'Vaitkus',       '+37061100002', '2025-10-03', TRUE, 'AQAAAAIAAYagAAAAEJpmZV/IrnPER8IBo05gt1ikTwOBvv2cyNyRRYhHdo/LNz1Q0fabvPOcXQD1+Zv9rw==',  TRUE),
 (3,  'egle@motorudumas.lt',       'Eglė',    'Jankauskienė',  NULL,           '2026-01-20', TRUE, 'AQAAAAIAAYagAAAAEMzTaA7Z8ht+A7IZRaPmts9X90hXjvK4Tx6Vavxv+XPYsbe81hu06/CJjkwfBdpGsA==',  FALSE),
 (4,  'tomas@motorudumas.lt',      'Tomas',   'Kazlauskas',    '+37061100004', '2026-02-11', TRUE, 'AQAAAAIAAYagAAAAEIDmI5WGbJmo0I9HDlgnjTZOo3M1hsDS/iQgvPZOFt40FNhzO9eadHv/iMJZlWBZRQ==',  TRUE),
 (5,  'ruta@motorudumas.lt',       'Rūta',    'Stankevičiūtė', NULL,           '2026-08-30', TRUE, 'AQAAAAIAAYagAAAAEH3ugpwgmxV+zuJ4h+vKGjlNLvuxzj2je6pLxHuesSwu+zMhzX1NWiwLQK9qnx09rw==',  FALSE),
 (6,  'jonas@motorudumas.lt',      'Jonas',   'Jonaitis',      '+37061100006', '2025-06-01', TRUE, 'AQAAAAIAAYagAAAAEIY5soRZMPFhUd9CuPMxEVRKjfSKmAHsMbJqujcw+/9f+86nOUe8GGH9HlQM3yE9xg==',  TRUE),
 (7,  'marius@propeleris.lt', 'Marius',  'Kairys',        '+37061100007', '2026-02-20', TRUE, 'AQAAAAIAAYagAAAAEOLxNjjTVTfNBna0euvZ0yT6vh+zgxgC1mpGehA7+IMHhxdBUpAqqIlRO79bb/CQHg==',  FALSE),
 (8,  'ieva@fpvcentras.lt',   'Ieva',    'Jonaitė',       NULL,           '2026-02-25', TRUE, 'AQAAAAIAAYagAAAAEIOxI4jLhVYHIwpotHj6fW666mGLoNA5ET5wqSGYCfZRAwnaC0WqYy1jV+7v8wkAVg==',  FALSE),
 (9,  'tadas@baterija.lt',    'Tadas',   'Rimkus',        NULL,           '2026-03-01', TRUE, 'AQAAAAIAAYagAAAAEPxR0l4W0dM06PFEmXFHHMPU3dq64/Se6oWrfnl+IYKR5pcBZMNQXGnk09Iu/eV/yg==',  FALSE),
 (10, 'greta@skrydis.lt',     'Greta',   'Balčiūnė',      NULL,           '2026-09-02', TRUE, 'AQAAAAIAAYagAAAAEISsF+yiBxaW9fNb7LgvnlCVdQKN1N+QXn678qCGTIljKKLQUWJgmUnf9wvMl6HZbg==', FALSE),
 (11, 'simona@motorudumas.lt',     'Simona',  'Lukšė',         '+37061100011', '2025-11-15', TRUE, 'AQAAAAIAAYagAAAAEORXKVKPtw4G3HrUtxpZ6VZRtfochQk+F7l0cNpK03VOU+MTSki0+m60sNXcTHdb9w==', TRUE),
 (12, 'karolis@motorudumas.lt',    'Karolis', 'Žukas',         NULL,           '2026-04-04', TRUE, 'AQAAAAIAAYagAAAAEM6VK4Xx+8etKXDZRJ5fSzU0XQ5STe9omMu2SSZ2mZJ2WY9tsXE9JJqn6aXzF4Palg==', FALSE),
 (13, 'rasa@motorudumas.lt',       'Rasa',    'Mockutė',       '+37061100013', '2025-07-07', TRUE, 'AQAAAAIAAYagAAAAELEV27Ig8PVodmgkB35csgZpdSCAEO8U/5lxzfiWqlKSleiNBuUHGuzv2ihvrzRMmg==', FALSE),
 (14, 'paulius@motorudumas.lt',    'Paulius', 'Navickas',      NULL,           CURRENT_DATE - 10, TRUE, 'AQAAAAIAAYagAAAAEO8mn56hkLFsUYtBs12wiFJGF9vD5GVcSyTvO881eNMvr5gkLzyE8qtBOcSMx6gM+g==', FALSE),
 (15, 'dovydas@motorudumas.lt',    'Dovydas', 'Urbonas',       NULL,           CURRENT_DATE - 30, TRUE, 'AQAAAAIAAYagAAAAEPxdFT/99wFSb2AisgfsAC+WjwkXpTzZ3lR4fxY5cfUHM6IoskcTnCgv3K+VEp23ZQ==', FALSE);

INSERT INTO pilotas (id, naudotojo_id, slapyvardis, regionas, lygis, profilio_matomumas, pageidaujamas_priminimo_budas) VALUES
 (1, 1,  'SkyFox', 'Kaunas',   'Profesionalas', 'Viešas',   'Svetainėje'),
 (2, 2,  'Orbit',  'Vilnius',  'Profesionalas', 'Viešas',   NULL),
 (3, 3,  'Volt',   'Vilnius',  'Pažengęs',      'Viešas',   'Elektroniniu paštu'),
 (4, 4,  'Nitro',  'Kaunas',   'Pažengęs',      'Viešas',   NULL),
 (5, 5,  'Pixel',  'Klaipėda', 'Pradedantysis', 'Privatus', NULL),
 (6, 15, 'Comet',  'Šiauliai', 'Pradedantysis', 'Viešas',   NULL);

INSERT INTO organizatorius (id, naudotojo_id, pareigos, paskyrimo_data) VALUES
 (1, 6,  'Lygos koordinatorius', '2025-06-01'),
 (2, 13, 'Renginių vadovė',      '2025-07-07');

INSERT INTO savanoris (id, naudotojo_id, pareigos, paskyrimo_data) VALUES
 (1, 11, 'Teisėja',          '2025-11-15'),
 (2, 12, 'Laiko matuotojas', '2026-04-04');

INSERT INTO remejas (id, naudotojo_id, imones_pavadinimas, kontaktinis_asmuo, svetaine, logotipo_nuoroda) VALUES
 (1, 7,  'UAB „Propeleris“',  'Marius Kairys',  'https://propeleris.example', NULL),
 (2, 8,  'UAB „FPV centras“', 'Ieva Jonaitė',   'https://fpvcentras.example', NULL),
 (3, 9,  'MB „Baterija“',     'Tadas Rimkus',   NULL,                         NULL),
 (4, 10, 'UAB „Skrydis“',     'Greta Balčiūnė', 'https://skrydis.example',    NULL);

-- ---------------------------------------------------------------- Trasos ir sezonai
INSERT INTO trasa (id, pavadinimas, vieta, ilgis_metrais, vartu_skaicius, darbo_pradzia, darbo_pabaiga, busena, sukurimo_data) VALUES
 (1, 'Kauno arena',      'Kaunas, Karaliaus Mindaugo pr. 50', 420, 12, '08:00', '20:00', 'Aktyvi',       '2026-02-15'),
 (2, 'Vilniaus angaras', 'Vilnius, Ozo g. 14',                380, 10, '10:00', '22:00', 'Aktyvi',       '2026-03-02'),
 (3, 'Klaipėdos uostas', 'Klaipėda, Nemuno g. 2',             510, 14, '09:00', '18:00', 'Remontuojama', '2026-05-20');

INSERT INTO sezonas (id, archyvavusio_organizatoriaus_id, pavadinimas, pradzios_data, pabaigos_data, prizu_fondo_suma, busena, archyvavimo_data) VALUES
 (1, 1,    '2026 pavasaris',  '2026-03-01', '2026-05-31', 1800.00, 'Archyvuotas', '2026-06-10'),
 (2, NULL, '2026 ruduo',      '2026-09-01', '2026-11-08', 1110.00, 'Pasibaigęs',  NULL),
 (3, NULL, '2026–2027 žiema', LEAST(DATE '2026-12-01', CURRENT_DATE - 14), GREATEST(DATE '2027-02-28', CURRENT_DATE + 60), 0.00, 'Aktyvus', NULL);

-- ---------------------------------------------------------------- Lenktynės
INSERT INTO lenktynes (id, trasos_id, sezono_id, organizatoriaus_id, pavadinimas, data, pradzios_laikas, registracijos_pabaiga, maks_dalyviu_skaicius, aprasymas, reitingines, busena, drono_kategorija) VALUES
 (1,  2, 1, 1, 'Pavasario taurė',          '2026-04-18',     '11:00', '2026-04-15',     24, 'Pavasario sezono uždarymo lenktynės.', TRUE,  'Įvykusios',    '5 colių dronas'),
 (2,  1, 2, 1, 'Savaitės taurė #38',       '2026-10-17',     '12:00', '2026-10-15',     24, NULL,                                   TRUE,  'Įvykusios',    '5 colių dronas'),
 (3,  1, 2, 1, 'Savaitės taurė #39',       '2026-10-24',     '12:00', '2026-10-22',     24, NULL,                                   TRUE,  'Įvykusios',    '5 colių dronas'),
 (4,  1, 2, 1, 'Savaitės taurė #40',       '2026-10-31',     '12:00', '2026-10-29',     24, NULL,                                   TRUE,  'Įvykusios',    '5 colių dronas'),
 (5,  2, 2, 1, 'Rudens finalas',           '2026-11-07',     '11:00', '2026-11-05',     24, 'Rudens sezono finalas – dvigubi taškai neskaičiuojami.', TRUE, 'Įvykusios', '5 colių dronas'),
 (6,  1, 3, 1, 'Žiemos prologas',          CURRENT_DATE - 8, '12:00', CURRENT_DATE - 10, 16, NULL,                                   TRUE,  'Įvykusios',    '5 colių dronas'),
 (7,  1, 3, 1, 'Žiemos atidarymas',        CURRENT_DATE - 3, '12:00', CURRENT_DATE - 5, 16, 'Pirmosios oficialios žiemos sezono lenktynės.', TRUE, 'Įvykusios', '5 colių dronas'),
 (8,  2, 3, 2, 'Tinywhoop draugiškos',     CURRENT_DATE - 2, '18:00', CURRENT_DATE - 4,  8, 'Draugiškos, reitingo neįtakojančios lenktynės.', FALSE, 'Įvykusios', 'Tinywhoop'),
 (9,  1, 3, 1, 'Žiemos taurė #1',          CURRENT_DATE,     '12:00', CURRENT_DATE - 2, 16, NULL,                                   TRUE,  'Vyksta',       '5 colių dronas'),
 (10, 1, 3, 1, 'Žiemos taurė #2',          CURRENT_DATE + 3, '12:00', CURRENT_DATE + 2, 16, 'Startas 12:00, pilotų instruktažas 11:30.', TRUE, 'Patvirtintos', '5 colių dronas'),
 (11, 3, 3, 2, 'Klaipėdos uosto sprintas', CURRENT_DATE + 5, '10:00', CURRENT_DATE + 3, 12, 'Lauko trasa prie uosto.',              TRUE,  'Atidėtos',     '5 colių dronas'),
 (12, 2, 3, 2, 'Tinywhoop vakaras',        CURRENT_DATE + 6, '18:30', CURRENT_DATE + 5,  4, 'Mažųjų dronų vakaras angare.',         FALSE, 'Planuojamos',  'Tinywhoop'),
 (13, 1, 3, 1, 'Žiemos taurė #3',          CURRENT_DATE + 12,'12:00', CURRENT_DATE + 10, 24, NULL,                                  TRUE,  'Planuojamos',  '5 colių dronas');

INSERT INTO registracija (id, piloto_id, lenktyniu_id, registracijos_data, starto_numeris, busena) VALUES
 (1, 1, 1, '2026-04-02', 1, 'Užregistruota'), (2, 3, 1, '2026-04-03', 2, 'Užregistruota'), (3, 2, 1, '2026-04-05', 3, 'Užregistruota'),
 (4, 1, 2, '2026-10-05', 1, 'Užregistruota'), (5, 3, 2, '2026-10-06', 2, 'Užregistruota'), (6, 2, 2, '2026-10-06', 3, 'Užregistruota'),
 (7, 4, 2, '2026-10-08', 4, 'Užregistruota'), (8, 5, 2, '2026-10-10', 5, 'Užregistruota'),
 (9, 1, 3, '2026-10-12', 1, 'Užregistruota'), (10, 2, 3, '2026-10-12', 2, 'Užregistruota'), (11, 3, 3, '2026-10-13', 3, 'Užregistruota'),
 (12, 4, 3, '2026-10-14', 4, 'Užregistruota'), (13, 5, 3, '2026-10-15', 5, 'Užregistruota'),
 (14, 1, 4, '2026-10-19', 1, 'Užregistruota'), (15, 2, 4, '2026-10-19', 2, 'Užregistruota'), (16, 3, 4, '2026-10-20', 3, 'Užregistruota'),
 (17, 4, 4, '2026-10-22', 4, 'Užregistruota'),
 (18, 1, 5, '2026-10-26', 1, 'Užregistruota'), (19, 3, 5, '2026-10-26', 2, 'Užregistruota'), (20, 2, 5, '2026-10-27', 3, 'Užregistruota'),
 (21, 4, 5, '2026-10-28', 4, 'Užregistruota'), (22, 5, 5, '2026-10-30', 5, 'Užregistruota'),
 (23, 2, 6, CURRENT_DATE - 15, 1, 'Užregistruota'), (24, 1, 6, CURRENT_DATE - 14, 2, 'Užregistruota'),
 (25, 3, 6, CURRENT_DATE - 13, 3, 'Užregistruota'), (26, 4, 6, CURRENT_DATE - 12, 4, 'Užregistruota'),
 (27, 1, 7, CURRENT_DATE - 9, 1, 'Užregistruota'), (28, 2, 7, CURRENT_DATE - 9, 2, 'Užregistruota'), (29, 3, 7, CURRENT_DATE - 8, 3, 'Užregistruota'),
 (30, 4, 7, CURRENT_DATE - 7, 4, 'Užregistruota'), (31, 5, 7, CURRENT_DATE - 6, 5, 'Užregistruota'),
 (32, 3, 8, CURRENT_DATE - 7, 1, 'Užregistruota'), (33, 5, 8, CURRENT_DATE - 6, 2, 'Užregistruota'), (34, 4, 8, CURRENT_DATE - 5, 3, 'Užregistruota'),
 (35, 1, 9, CURRENT_DATE - 6, 1, 'Užregistruota'), (36, 2, 9, CURRENT_DATE - 6, 2, 'Užregistruota'), (37, 3, 9, CURRENT_DATE - 5, 3, 'Užregistruota'),
 (38, 4, 9, CURRENT_DATE - 4, 4, 'Užregistruota'), (39, 5, 9, CURRENT_DATE - 3, 5, 'Užregistruota'),
 (40, 1, 10, CURRENT_DATE - 2, 1, 'Užregistruota'), (41, 2, 10, CURRENT_DATE - 1, 2, 'Užregistruota'),
 (42, 1, 11, CURRENT_DATE - 6, 1, 'Užregistruota'), (43, 4, 11, CURRENT_DATE - 5, 2, 'Užregistruota'),
 (44, 3, 12, CURRENT_DATE - 4, 1, 'Užregistruota'), (45, 5, 12, CURRENT_DATE - 4, 2, 'Užregistruota'),
 (46, 4, 12, CURRENT_DATE - 3, 3, 'Užregistruota'), (47, 2, 12, CURRENT_DATE - 2, 4, 'Užregistruota');

-- ---------------------------------------------------------------- Rezultatai (taškai: 25, 18, 15, 12, 10, 8, 6, 4, 2, 1)
INSERT INTO rezultatas (id, registracijos_id, savanorio_id, geriausias_rato_laikas, bendras_laikas, uzimta_vieta, taskai, busena, paneigimo_priezastis, irasymo_data) VALUES
 (1,  1, 1, 22.95, 138.2, 1, 25, 'Patvirtintas', NULL, '2026-04-18'),
 (2,  2, 1, 23.10, 139.0, 2, 18, 'Patvirtintas', NULL, '2026-04-18'),
 (3,  3, 1, 23.40, 140.6, 3, 15, 'Patvirtintas', NULL, '2026-04-18'),
 (4,  4, 1, 22.31, 134.1, 1, 25, 'Patvirtintas', NULL, '2026-10-17'),
 (5,  5, 1, 22.47, 135.0, 2, 18, 'Patvirtintas', NULL, '2026-10-17'),
 (6,  6, 1, 22.48, 135.6, 3, 15, 'Patvirtintas', NULL, '2026-10-17'),
 (7,  7, 1, 23.32, 140.2, 4, 12, 'Patvirtintas', NULL, '2026-10-17'),
 (8,  8, 1, 25.90, 155.3, 5, 10, 'Patvirtintas', NULL, '2026-10-17'),
 (9,  9, 2, 22.05, 133.2, 1, 25, 'Patvirtintas', NULL, '2026-10-24'),
 (10, 10, 2, 22.10, 134.0, 2, 18, 'Patvirtintas', NULL, '2026-10-24'),
 (11, 11, 2, 22.52, 134.9, 3, 15, 'Patvirtintas', NULL, '2026-10-24'),
 (12, 12, 2, 23.10, 139.1, 4, 12, 'Patvirtintas', NULL, '2026-10-24'),
 (13, 13, 2, 25.70, 154.0, 5, 10, 'Patvirtintas', NULL, '2026-10-24'),
 (14, 14, 1, 21.97, 132.8, 1, 25, 'Patvirtintas', NULL, '2026-10-31'),
 (15, 15, 1, 22.26, 134.4, 2, 18, 'Patvirtintas', NULL, '2026-10-31'),
 (16, 16, 1, 22.63, 135.2, 3, 15, 'Patvirtintas', NULL, '2026-10-31'),
 (17, 17, 1, 23.05, 138.7, NULL, NULL, 'Paneigtas', 'Praleisti 7 vartai trečiame rate', '2026-10-31'),
 (18, 18, 2, 21.84, 131.9, 1, 25, 'Patvirtintas', NULL, '2026-11-07'),
 (19, 19, 2, 22.59, 134.6, 2, 18, 'Patvirtintas', NULL, '2026-11-07'),
 (20, 20, 2, 22.30, 135.0, 3, 15, 'Patvirtintas', NULL, '2026-11-07'),
 (21, 21, 2, 23.18, 139.5, 4, 12, 'Patvirtintas', NULL, '2026-11-07'),
 (22, 22, 2, 25.61, 152.8, 5, 10, 'Patvirtintas', NULL, '2026-11-07'),
 (23, 23, 1, 22.02, 132.5, 1, 25, 'Patvirtintas', NULL, CURRENT_DATE - 8),
 (24, 24, 1, 21.95, 133.0, 2, 18, 'Patvirtintas', NULL, CURRENT_DATE - 8),
 (25, 25, 1, 22.44, 134.1, 3, 15, 'Patvirtintas', NULL, CURRENT_DATE - 8),
 (26, 26, 1, 22.98, 137.9, 4, 12, 'Patvirtintas', NULL, CURRENT_DATE - 8),
 -- „Žiemos atidarymas“ ir „Tinywhoop draugiškos“: įrašyti, laukia reitingo perskaičiavimo
 (27, 27, 2, 21.90, 132.0, 1, NULL, 'Laukia patvirtinimo', NULL, CURRENT_DATE - 3),
 (28, 28, 2, 22.15, 133.1, 2, NULL, 'Laukia patvirtinimo', NULL, CURRENT_DATE - 3),
 (29, 29, 2, 22.40, 133.8, 3, NULL, 'Laukia patvirtinimo', NULL, CURRENT_DATE - 3),
 (30, 30, 2, 23.00, 138.0, 4, NULL, 'Laukia patvirtinimo', NULL, CURRENT_DATE - 3),
 (31, 31, 2, 25.20, 150.4, 5, NULL, 'Laukia patvirtinimo', NULL, CURRENT_DATE - 3),
 (32, 32, 1, 14.20, 88.0,  1, NULL, 'Laukia patvirtinimo', NULL, CURRENT_DATE - 2),
 (33, 33, 1, 15.10, 92.4,  2, NULL, 'Laukia patvirtinimo', NULL, CURRENT_DATE - 2),
 (34, 34, 1, 15.50, 95.1,  3, NULL, 'Laukia patvirtinimo', NULL, CURRENT_DATE - 2);

-- Reitingai: taškų suma iš patvirtintų rezultatų. 2026 rudenį Orbit ir Volt surinko po 66 tšk. (lygiųjų taisyklė)
INSERT INTO reitingas (id, piloto_id, sezono_id, taskai, vieta, pokytis, dalyvauta_lenktyniu, laimeta_lenktyniu, kategorija) VALUES
 (1,  1, 1, 25,  1, 0, 1, 1, '5 colių dronas'),
 (2,  3, 1, 18,  2, 0, 1, 0, '5 colių dronas'),
 (3,  2, 1, 15,  3, 0, 1, 0, '5 colių dronas'),
 (4,  1, 2, 100, 1, 0, 4, 4, '5 colių dronas'),
 (5,  2, 2, 66,  2, 0, 4, 0, '5 colių dronas'),
 (6,  3, 2, 66,  3, 0, 4, 0, '5 colių dronas'),
 (7,  4, 2, 36,  4, 0, 3, 0, '5 colių dronas'),
 (8,  5, 2, 30,  5, 0, 3, 0, '5 colių dronas'),
 (9,  2, 3, 25,  1, 0, 1, 1, '5 colių dronas'),
 (10, 1, 3, 18,  2, 0, 1, 0, '5 colių dronas'),
 (11, 3, 3, 15,  3, 0, 1, 0, '5 colių dronas'),
 (12, 4, 3, 12,  4, 0, 1, 0, '5 colių dronas');

INSERT INTO pasiekimas (id, pavadinimas, aprasymas, ikonos_nuoroda) VALUES
 (1, 'Pirmoji pergalė',    'Laimėtos pirmosios reitinginės lenktynės',          'pasiekimai/pergale.svg'),
 (2, 'Podiumas',           'Užimta vieta prizininkų trejetuke',                 'pasiekimai/podiumas.svg'),
 (3, 'Greičiausias ratas', 'Greičiausias ratas reitinginėse lenktynėse',        'pasiekimai/ratas.svg'),
 (4, 'Dešimt startų',      'Dalyvauta dešimtyje reitinginių lenktynių',         'pasiekimai/startai.svg');

INSERT INTO piloto_pasiekimas (id, piloto_id, pasiekimo_id, suteikimo_data) VALUES
 (1, 1, 1, '2026-04-18'), (2, 1, 2, '2026-04-18'), (3, 1, 3, '2026-10-17'),
 (4, 2, 2, '2026-04-18'), (5, 2, 1, CURRENT_DATE - 8);

-- ---------------------------------------------------------------- Vaizdo įrašai
INSERT INTO vaizdo_irasas (id, piloto_id, lenktyniu_id, vertinusio_savanorio_id, nuoroda, ikelimo_data, busena, ivertintas_laikas, atmetimo_priezastis, vertinimo_data) VALUES
 (1, 1, 7, 1,    'https://www.youtube.com/watch?v=Zt4Lq8m2XfA', CURRENT_DATE - 3 + TIME '19:40', 'Priimtas',            21.90, NULL, CURRENT_DATE - 2),
 (2, 3, 9, NULL, 'https://youtu.be/dQ9xK2Lm0aA',                CURRENT_DATE - 1 + TIME '19:12', 'Laukia patvirtinimo', NULL,  NULL, NULL),
 (3, 4, 9, NULL, 'https://www.youtube.com/watch?v=7hTr0aBc123', CURRENT_DATE - 1 + TIME '08:40', 'Laukia patvirtinimo', NULL,  NULL, NULL),
 (4, 5, 9, NULL, 'https://youtu.be/Qm19pLx0Kd4',                CURRENT_DATE - 1 + TIME '21:03', 'Laukia patvirtinimo', NULL,  NULL, NULL);

-- ---------------------------------------------------------------- Priminimai ir orų patikrinimai
INSERT INTO oru_patikrinimas (id, lenktyniu_id, organizatoriaus_id, tikrinimo_laikas, temperatura, vejo_greitis, krituliu_kiekis, tinkamos_salygos) VALUES
 (1, 11, 2, CURRENT_DATE - 1 + TIME '09:15', 4.2, 12.6, 3.1, FALSE);

INSERT INTO priminimas (id, piloto_id, lenktyniu_id, turinys, budas, siuntimo_laikas, issiustas, sukurimo_data) VALUES
 (1, 1, 11, 'Lenktynės „Klaipėdos uosto sprintas“ atidėtos dėl netinkamų oro sąlygų. Nauja data bus paskelbta.', 'Svetainėje', CURRENT_DATE - 1 + TIME '09:20', TRUE, CURRENT_DATE - 1),
 (2, 4, 11, 'Lenktynės „Klaipėdos uosto sprintas“ atidėtos dėl netinkamų oro sąlygų. Nauja data bus paskelbta.', 'Svetainėje', CURRENT_DATE - 1 + TIME '09:20', TRUE, CURRENT_DATE - 1),
 (3, 1, 13, 'Primename: registracija į „Žiemos taurė #3“ baigiasi ' || to_char(CURRENT_DATE + 10, 'YYYY-MM-DD') || '.', 'Svetainėje', CURRENT_DATE + 9 + TIME '09:00', FALSE, CURRENT_DATE - 1);

-- ---------------------------------------------------------------- Naujienos ir naujienlaiškiai
INSERT INTO naujiena (id, organizatoriaus_id, pavadinimas, turinys, autorius, paskelbimo_data, atnaujinimo_data, nuotraukos_nuoroda, paskelbta) VALUES
 (1, 1, 'Prasideda žiemos sezonas', 'Nuo gruodžio savaitinės lenktynės persikelia į uždaras trasas. Registracija į pirmąsias žiemos lenktynes jau atidaryta, o vietų skaičius ribotas, todėl registruokitės laiku. Žiemos sezone įskaitomos 12 reitinginių lenktynių, o prizų fondą papildo rėmėjų prizai.', 'Jonas Jonaitis', '2026-11-25', NULL, NULL, TRUE),
 (2, 1, 'Nauja trasa Vilniuje', 'Vilniaus angare įrengta nauja 380 m trasa su 10 vartų ir LED apšvietimu. Trasa dirba kasdien nuo 10 iki 22 val., treniruočių laiką galima rezervuoti svetainėje.', 'Jonas Jonaitis', '2026-10-20', NULL, NULL, TRUE),
 (3, 2, 'Rudens finalo rezultatai', 'Rudens finalą Vilniaus angare laimėjo SkyFox, greičiausią ratą įveikęs per 21,84 s. Antra finišavo Volt, trečias – Orbit. Rudens sezoną Orbit ir Volt baigė surinkę po 66 taškus.', 'Rasa Mockutė', '2026-11-08', '2026-11-09', NULL, TRUE),
 (4, 1, 'Techninė patikra: ką patikrinti prieš lenktynes', 'Propelerių apsaugos, baterijų įtampa ir vaizdo kanalo nustatymai – trumpas sąrašas, kurį tikriname prieš kiekvieną startą.', 'Jonas Jonaitis', '2026-10-28', NULL, NULL, TRUE),
 (5, 2, 'Prie lygos prisijungė naujas rėmėjas', 'UAB „Skrydis“ žiemos sezonui siūlo lenktyninių variklių ir propelerių rinkinius.', 'Rasa Mockutė', CURRENT_DATE - 2, NULL, NULL, TRUE),
 (6, 1, 'Žiemos taurės #2 tvarkaraštis', 'Juodraštis: instruktažas 11:30, kvalifikacija 12:00, finalai 15:00.', 'Jonas Jonaitis', CURRENT_DATE, NULL, NULL, FALSE);

INSERT INTO naujienlaiskis (id, naujienos_id, tema, turinys, issiuntimo_laikas) VALUES
 (1, 1, 'Savaitės apžvalga: prasideda žiemos sezonas', 'Žiemos sezonas jau prasidėjo – registruokitės į pirmąsias lenktynes ir peržiūrėkite naujus trasų darbo laikus.', '2026-11-30 09:00');

INSERT INTO naujienlaiskio_gavejas (id, naujienlaiskio_id, naudotojo_id) VALUES
 (1, 1, 1), (2, 1, 2), (3, 1, 4), (4, 1, 6), (5, 1, 11);

-- ---------------------------------------------------------------- Rėmėjų prizai
INSERT INTO remejo_prizas (id, remejo_id, sezono_id, patvirtinusio_organizatoriaus_id, laimetojo_piloto_id, pavadinimas, aprasymas, verte, uzimama_vieta, busena, atmetimo_priezastis, registravimo_data) VALUES
 (1, 1, 1, 1, 1,    'Akumuliatorių kroviklis',   'Keturių kanalų LiPo kroviklis',          900.00, 1,    'Įteiktas',            NULL, '2026-03-05'),
 (2, 2, 1, 1, 3,    'FPV šalmas',                'Šalmas su integruotu ekranu',            600.00, 2,    'Įteiktas',            NULL, '2026-03-09'),
 (3, 3, 1, 1, 2,    'Baterijų dėklas',           'Ugniai atsparus baterijų dėklas',        300.00, 3,    'Įteiktas',            NULL, '2026-03-12'),
 (4, 1, 2, 1, NULL, 'Profesionalus dronų rėmas', 'Anglies pluošto 5 colių rėmas',          450.00, 1,    'Patvirtintas',        NULL, '2026-09-04'),
 (5, 2, 2, 1, NULL, 'FPV akiniai',               'Skaitmeniniai FPV akiniai',              380.00, 2,    'Patvirtintas',        NULL, '2026-09-10'),
 (6, 3, 2, 1, NULL, 'LiPo baterijų rinkinys',    'Šešios 6S baterijos',                    120.00, 3,    'Patvirtintas',        NULL, '2026-09-15'),
 (7, 4, 2, 1, NULL, 'Varikliai (4 vnt.)',        'Lenktyninių variklių komplektas',        160.00, NULL, 'Patvirtintas',        NULL, '2026-09-20'),
 (8, 4, 3, NULL, NULL, 'Propelerių rinkinys',    'Dvidešimt porų lenktyninių propelerių',   90.00, 1,    'Laukia patvirtinimo', NULL, CURRENT_DATE - 1),
 (9, 2, 3, 1, NULL, 'Vaizdo siųstuvas',          'Analoginis vaizdo siųstuvas',            140.00, 2,    'Atmestas',            'Prizų fondui siūlomi tik nauji, dar neparduoti produktai', CURRENT_DATE - 4);

-- ---------------------------------------------------------------- Treniruočių rezervacijos
INSERT INTO treniruotes_rezervacija (id, piloto_id, trasos_id, data, pradzios_laikas, trukme_minutemis, pastaba, busena) VALUES
 (1, 2, 1, CURRENT_DATE + 1, '10:00',  60, NULL,                               'Patvirtinta'),
 (2, 3, 1, CURRENT_DATE + 1, '14:00', 120, 'Treniruosiu startus',              'Patvirtinta'),
 (3, 4, 1, CURRENT_DATE + 2, '09:00',  90, NULL,                               'Patvirtinta'),
 (4, 5, 2, CURRENT_DATE + 1, '18:00',  60, NULL,                               'Patvirtinta'),
 (5, 1, 1, CURRENT_DATE + 2, '16:00',  60, 'Naujas rėmas, bandomasis skrydis', 'Atšaukta'),
 (6, 1, 1, CURRENT_DATE - 4, '15:00',  60, NULL,                               'Įvykusi');

-- Tapatybės sekų atstatymas po įrašų su nurodytais ID
DO $$
DECLARE t text;
BEGIN
  FOREACH t IN ARRAY ARRAY['prisijunges_naudotojas','pilotas','organizatorius','savanoris','remejas','trasa','sezonas',
                           'lenktynes','registracija','rezultatas','reitingas','pasiekimas','piloto_pasiekimas',
                           'vaizdo_irasas','oru_patikrinimas','priminimas','naujiena','naujienlaiskis',
                           'naujienlaiskio_gavejas','remejo_prizas','treniruotes_rezervacija'] LOOP
    EXECUTE format('SELECT setval(pg_get_serial_sequence(%L, ''id''), COALESCE((SELECT MAX(id) FROM %I), 0) + 1, false)', t, t);
  END LOOP;
END $$;
