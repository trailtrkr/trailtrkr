-- Idempotent reference & starter domain seed data for TrailTrkr_InitialSchema.sql (PostgreSQL + PostGIS)
BEGIN;

INSERT INTO "AspNetRoles" ("Id", "Name", "NormalizedName", "ConcurrencyStamp") VALUES
    ('10000000-0000-0000-0000-000000000001', 'TrailUser', 'TRAILUSER', 'seed-role-trailuser'),
    ('10000000-0000-0000-0000-000000000002', 'Reviewer', 'REVIEWER', 'seed-role-reviewer'),
    ('10000000-0000-0000-0000-000000000003', 'Scientist', 'SCIENTIST', 'seed-role-scientist'),
    ('10000000-0000-0000-0000-000000000004', 'Admin', 'ADMIN', 'seed-role-admin'),
    ('10000000-0000-0000-0000-000000000005', 'City', 'CITY', 'seed-role-city')
ON CONFLICT DO NOTHING;

INSERT INTO "AspNetUsers"
    ("Id", "DisplayName", "CreatedAt", "UserName", "NormalizedUserName", "Email", "NormalizedEmail",
     "EmailConfirmed", "PhoneNumberConfirmed", "TwoFactorEnabled", "LockoutEnabled", "AccessFailedCount")
VALUES
    ('99999999-9999-9999-9999-999999999901', 'Trail Explorer', '2026-11-15T12:00:00Z',
     'explorer@trailtrkr.local', 'EXPLORER@TRAILTRKR.LOCAL', 'explorer@trailtrkr.local', 'EXPLORER@TRAILTRKR.LOCAL',
     TRUE, FALSE, FALSE, FALSE, 0),
    ('88888888-8888-8888-8888-888888888801', 'Indiana DNR Park Rangers', '2026-11-15T12:00:00Z',
     'rangers@trailtrkr.local', 'RANGERS@TRAILTRKR.LOCAL', 'rangers@trailtrkr.local', 'RANGERS@TRAILTRKR.LOCAL',
     TRUE, FALSE, FALSE, FALSE, 0),
    ('88888888-8888-8888-8888-888888888802', 'Purdue Ecological Lab', '2026-11-15T12:00:00Z',
     'scientist@trailtrkr.local', 'SCIENTIST@TRAILTRKR.LOCAL', 'scientist@trailtrkr.local', 'SCIENTIST@TRAILTRKR.LOCAL',
     TRUE, FALSE, FALSE, FALSE, 0),
    ('88888888-8888-8888-8888-888888888803', 'City Parks Department', '2026-11-15T12:00:00Z',
     'city@trailtrkr.local', 'CITY@TRAILTRKR.LOCAL', 'city@trailtrkr.local', 'CITY@TRAILTRKR.LOCAL',
     TRUE, FALSE, FALSE, FALSE, 0),
    ('88888888-8888-8888-8888-888888888811', 'Maya Lin', '2026-11-15T12:00:00Z',
     'maya@trailtrkr.local', 'MAYA@TRAILTRKR.LOCAL', 'maya@trailtrkr.local', 'MAYA@TRAILTRKR.LOCAL',
     TRUE, FALSE, FALSE, FALSE, 0),
    ('88888888-8888-8888-8888-888888888812', 'Alex Rivera', '2026-11-15T12:00:00Z',
     'alex@trailtrkr.local', 'ALEX@TRAILTRKR.LOCAL', 'alex@trailtrkr.local', 'ALEX@TRAILTRKR.LOCAL',
     TRUE, FALSE, FALSE, FALSE, 0)
ON CONFLICT DO NOTHING;

INSERT INTO trail_sources (id, name, website_url) VALUES
    ('12000000-0000-0000-0000-000000000001', 'Indiana DNR & Purdue Parks', 'https://www.in.gov/dnr/'),
    ('12000000-0000-0000-0000-000000000002', 'City Parks & Recreation', NULL)
ON CONFLICT (id) DO NOTHING;

INSERT INTO report_types (id, code, name, description) VALUES
    ('20000000-0000-0000-0000-000000000001', 'WILDLIFE_OBSERVATION', 'Flora, Fauna & Nature Discovery',
     'Sightings of wildlife, wildflowers, fungi, invasive plants, or sensitive species.'),
    ('20000000-0000-0000-0000-000000000002', 'TRAIL_CONDITION', 'Trail Break, Weather & Landscape',
     'Trail breaks, obstructions, flooding, erosion, weird weather, or landscape phenomena.')
ON CONFLICT (id) DO NOTHING;

INSERT INTO report_statuses (id, code, name, description) VALUES
    ('30000000-0000-0000-0000-000000000001', 'UNREVIEWED', 'Unreviewed', 'Awaiting reviewer confirmation.'),
    ('30000000-0000-0000-0000-000000000002', 'VERIFIED', 'Verified', 'Confirmed by a trail reviewer.'),
    ('30000000-0000-0000-0000-000000000003', 'REJECTED', 'Rejected', 'Marked inaccurate or out of date.')
ON CONFLICT (id) DO NOTHING;

INSERT INTO condition_types (id, code, name, description) VALUES
    ('40000000-0000-0000-0000-000000000001', 'OBSTRUCTION', 'Trail Break / Obstruction', 'Downed trees, washouts, or blocked path.'),
    ('40000000-0000-0000-0000-000000000002', 'FLOODING', 'Flooding / High Water', 'Standing water, swollen creeks, or submerged boardwalks.'),
    ('40000000-0000-0000-0000-000000000003', 'EROSION', 'Erosion / Landslide', 'Soil slippage, undercut banks, or collapsed ridge.'),
    ('40000000-0000-0000-0000-000000000004', 'SURFACE_DAMAGE', 'Surface Damage / Mud', 'Deep mud, exposed roots, or icy trail surface.'),
    ('40000000-0000-0000-0000-000000000005', 'INFRASTRUCTURE_DAMAGE', 'Bridge / Sign Damage', 'Broken footbridge, missing blaze, or damaged railing.'),
    ('40000000-0000-0000-0000-000000000006', 'HAZARDOUS_CONDITION', 'Weird Weather / Hazard', 'Microclimate fog, lightning damage, frost flowers, or severe wind.'),
    ('40000000-0000-0000-0000-000000000007', 'OTHER', 'Landscape Phenomenon / Other', 'Unusual rock formations, sinkholes, ice formations, or other sights.')
ON CONFLICT (id) DO NOTHING;

INSERT INTO species (id, scientific_name, common_name, taxonomic_group, description, created_at, updated_at) VALUES
    ('50000000-0000-0000-0000-000000000001', 'Odocoileus virginianus', 'White-tailed deer', 'Fauna • Mammal', 'Common woodland deer active near dawn and dusk.', '2026-11-15T12:00:00Z', '2026-11-15T12:00:00Z'),
    ('50000000-0000-0000-0000-000000000002', 'Ardea herodias', 'Great blue heron', 'Fauna • Bird', 'Large wading bird common in Indiana wetlands and bogs.', '2026-11-15T12:00:00Z', '2026-11-15T12:00:00Z'),
    ('50000000-0000-0000-0000-000000000003', 'Terrapene carolina', 'Eastern box turtle', 'Fauna • Reptile', 'Terrestrial woodland turtle; keep distance and never relocate.', '2026-11-15T12:00:00Z', '2026-11-15T12:00:00Z'),
    ('50000000-0000-0000-0000-000000000004', 'Dryocopus pileatus', 'Pileated woodpecker', 'Fauna • Bird', 'Large forest woodpecker with bright red crest.', '2026-11-15T12:00:00Z', '2026-11-15T12:00:00Z'),
    ('50000000-0000-0000-0000-000000000005', 'Lupinus perennis', 'Wild sundial lupine', 'Flora • Wildflower', 'Native prairie/dune wildflower vital to Karner blue butterflies.', '2026-11-15T12:00:00Z', '2026-11-15T12:00:00Z'),
    ('50000000-0000-0000-0000-000000000006', 'Trillium grandiflorum', 'Large-flowered trillium', 'Flora • Wildflower', 'Sensitive spring ephemeral wildflower in rich hardwood forests.', '2026-11-15T12:00:00Z', '2026-11-15T12:00:00Z'),
    ('50000000-0000-0000-0000-000000000007', 'Alliaria petiolata', 'Garlic mustard', 'Flora • Invasive Plant', 'Aggressive invasive woodland herb that crowds out native wildflowers.', '2026-11-15T12:00:00Z', '2026-11-15T12:00:00Z'),
    ('50000000-0000-0000-0000-000000000008', 'Morchella americana', 'Yellow morel mushroom', 'Fungi', 'Distinctive honeycomb-capped spring mushroom near dead elms and ashes.', '2026-11-15T12:00:00Z', '2026-11-15T12:00:00Z'),
    ('50000000-0000-0000-0000-000000000009', 'Danaus plexippus', 'Monarch butterfly', 'Fauna • Insect', 'Migratory pollinator dependent on native milkweed habitats.', '2026-11-15T12:00:00Z', '2026-11-15T12:00:00Z')
ON CONFLICT (id) DO NOTHING;

INSERT INTO trails (id, trail_source_id, external_trail_id, name, description, length_miles, difficulty, trailhead, path, created_at, updated_at) VALUES
    ('11111111-1111-1111-1111-111111111101', '12000000-0000-0000-0000-000000000001', 'eagle-creek-ridge',
     'Eagle Creek Ridge Loop',
     'Eagle Creek Park • Indianapolis, IN. Scenic single-track loop winding along rolling hardwood ridges overlooking Eagle Creek Reservoir.',
     4.200, 1,
     ST_SetSRID(ST_MakePoint(-86.3037, 39.8651), 4326),
     ST_GeomFromText('LINESTRING(-86.3037 39.8651, -86.3012 39.8678, -86.2968 39.8694, -86.2942 39.8665, -86.2974 39.8628, -86.3018 39.8632, -86.3037 39.8651)', 4326),
     '2026-11-15T12:00:00Z', '2026-11-15T12:00:00Z'),
    ('11111111-1111-1111-1111-111111111102', '12000000-0000-0000-0000-000000000001', 'turkey-run-canyon',
     'Trail 3: Ladders & Canyons',
     'Turkey Run State Park • Marshall, IN. Iconic rugged canyon hike through deep sandstone ravines, shallow creek beds, and wooden ladders.',
     2.100, 2,
     ST_SetSRID(ST_MakePoint(-87.2008, 39.8858), 4326),
     ST_GeomFromText('LINESTRING(-87.2008 39.8858, -87.1982 39.8879, -87.1948 39.8874, -87.1932 39.8842, -87.1966 39.8825, -87.1996 39.8841, -87.2008 39.8858)', 4326),
     '2026-11-15T12:00:00Z', '2026-11-15T12:00:00Z'),
    ('11111111-1111-1111-1111-111111111103', '12000000-0000-0000-0000-000000000001', 'celery-bog-marsh',
     'Celery Bog Perimeter Trail',
     'Celery Bog Nature Area • West Lafayette, IN. Gentle paved and boardwalk path around wetland habitats near Purdue.',
     3.400, 0,
     ST_SetSRID(ST_MakePoint(-86.9428, 40.4494), 4326),
     ST_GeomFromText('LINESTRING(-86.9428 40.4494, -86.9401 40.4521, -86.9355 40.4526, -86.9324 40.4498, -86.9348 40.4465, -86.9402 40.4472, -86.9428 40.4494)', 4326),
     '2026-11-15T12:00:00Z', '2026-11-15T12:00:00Z'),
    ('11111111-1111-1111-1111-111111111104', '12000000-0000-0000-0000-000000000001', 'dunes-succession',
     'Diana of the Dunes Dare',
     'Indiana Dunes National Park • Porter, IN. Climbs sandy dune ridges through oak savanna ecosystems overlooking Lake Michigan.',
     1.800, 1,
     ST_SetSRID(ST_MakePoint(-87.0872, 41.6305), 4326),
     ST_GeomFromText('LINESTRING(-87.0872 41.6305, -87.0856 41.6334, -87.0821 41.6352, -87.0795 41.6336, -87.0831 41.6311, -87.0872 41.6305)', 4326),
     '2026-11-15T12:00:00Z', '2026-11-15T12:00:00Z'),
    ('11111111-1111-1111-1111-111111111105', '12000000-0000-0000-0000-000000000001', 'brown-county-ogle',
     'Ogle Hollow Nature Preserve',
     'Brown County State Park • Nashville, IN. Self-guided loop descending a cool north-facing slope where rare yellowwood trees thrive.',
     1.500, 1,
     ST_SetSRID(ST_MakePoint(-86.2451, 39.1583), 4326),
     ST_GeomFromText('LINESTRING(-86.2451 39.1583, -86.2432 39.1604, -86.2398 39.1597, -86.2406 39.1566, -86.2438 39.1569, -86.2451 39.1583)', 4326),
     '2026-11-15T12:00:00Z', '2026-11-15T12:00:00Z')
ON CONFLICT (id) DO NOTHING;

INSERT INTO safety_factors (id, code, name, description, default_weight, is_enabled, created_at, updated_at) VALUES
    ('60000000-0000-0000-0000-000000000001', 'SURFACE_CONDITION', 'Surface & Mud', 'Recent surface damage, mud, or ice reports.', 0.350000, TRUE, '2026-11-15T12:00:00Z', '2026-11-15T12:00:00Z'),
    ('60000000-0000-0000-0000-000000000002', 'WATER_CROSSING', 'Flooding & Creeks', 'Flooding and creek crossing advisories.', 0.350000, TRUE, '2026-11-15T12:00:00Z', '2026-11-15T12:00:00Z'),
    ('60000000-0000-0000-0000-000000000003', 'INFRASTRUCTURE', 'Bridges & Obstructions', 'Downed trees and trail infrastructure status.', 0.300000, TRUE, '2026-11-15T12:00:00Z', '2026-11-15T12:00:00Z')
ON CONFLICT (id) DO NOTHING;

INSERT INTO trail_safety_assessments (id, trail_id, score, algorithm_version, assessed_at) VALUES
    ('71000000-0000-0000-0000-000000000001', '11111111-1111-1111-1111-111111111101', 0.910000, 'trail-safety-v1.2', NOW() - INTERVAL '3 hours'),
    ('71000000-0000-0000-0000-000000000002', '11111111-1111-1111-1111-111111111102', 0.640000, 'trail-safety-v1.2', NOW() - INTERVAL '3 hours'),
    ('71000000-0000-0000-0000-000000000003', '11111111-1111-1111-1111-111111111103', 0.960000, 'trail-safety-v1.2', NOW() - INTERVAL '3 hours'),
    ('71000000-0000-0000-0000-000000000004', '11111111-1111-1111-1111-111111111104', 0.880000, 'trail-safety-v1.2', NOW() - INTERVAL '3 hours')
ON CONFLICT (id) DO NOTHING;

INSERT INTO trail_safety_assessment_factors (assessment_id, safety_factor_id, factor_value, weight_used, contribution) VALUES
    ('71000000-0000-0000-0000-000000000001', '60000000-0000-0000-0000-000000000001', 0.920000, 0.350000, 0.322000),
    ('71000000-0000-0000-0000-000000000001', '60000000-0000-0000-0000-000000000002', 0.950000, 0.350000, 0.332500),
    ('71000000-0000-0000-0000-000000000001', '60000000-0000-0000-0000-000000000003', 0.870000, 0.300000, 0.261000)
ON CONFLICT (assessment_id, safety_factor_id) DO NOTHING;

INSERT INTO official_trail_notices (id, trail_id, published_by_id, notice_type, title, description, effective_from, effective_until, published_at, updated_at, withdrawn_at) VALUES
    ('70000000-0000-0000-0000-000000000001', '11111111-1111-1111-1111-111111111105', '88888888-8888-8888-8888-888888888801', 4,
     'Official Closure: Lower Ravine Footbridge Replacement',
     'The lower ravine bridge is closed to all hikers while decking timbers are replaced.',
     NOW() - INTERVAL '2 days', NOW() + INTERVAL '5 days', NOW() - INTERVAL '2 days', NOW() - INTERVAL '2 days', NULL),
    ('70000000-0000-0000-0000-000000000002', '11111111-1111-1111-1111-111111111102', '88888888-8888-8888-8888-888888888801', 0,
     'Canyon Creek Water Advisory',
     'Sandstone steps are slick after rain; waterproof boots recommended.',
     NOW() - INTERVAL '1 day', NOW() + INTERVAL '3 days', NOW() - INTERVAL '1 day', NOW() - INTERVAL '1 day', NULL)
ON CONFLICT (id) DO NOTHING;

INSERT INTO reports (id, submitted_by_id, report_type_id, report_status_id, trail_id, location, submitted_at, updated_at, visibility, is_anonymous, submission_request_id) VALUES
    ('75000000-0000-0000-0000-000000000001', '88888888-8888-8888-8888-888888888811', '20000000-0000-0000-0000-000000000001', '30000000-0000-0000-0000-000000000002', '11111111-1111-1111-1111-111111111103',
     ST_SetSRID(ST_MakePoint(-86.9401, 40.4521), 4326), NOW() - INTERVAL '5 hours', NOW() - INTERVAL '4 hours', 0, FALSE, '76000000-0000-0000-0000-000000000001'),
    ('75000000-0000-0000-0000-000000000002', '88888888-8888-8888-8888-888888888812', '20000000-0000-0000-0000-000000000002', '30000000-0000-0000-0000-000000000001', '11111111-1111-1111-1111-111111111103',
     ST_SetSRID(ST_MakePoint(-86.9324, 40.4498), 4326), NOW() - INTERVAL '2 hours', NOW() - INTERVAL '2 hours', 0, FALSE, '76000000-0000-0000-0000-000000000002'),
    ('75000000-0000-0000-0000-000000000003', '88888888-8888-8888-8888-888888888811', '20000000-0000-0000-0000-000000000002', '30000000-0000-0000-0000-000000000002', '11111111-1111-1111-1111-111111111102',
     ST_SetSRID(ST_MakePoint(-87.1948, 39.8874), 4326), NOW() - INTERVAL '18 hours', NOW() - INTERVAL '16 hours', 0, FALSE, '76000000-0000-0000-0000-000000000003'),
    ('75000000-0000-0000-0000-000000000004', '88888888-8888-8888-8888-888888888812', '20000000-0000-0000-0000-000000000001', '30000000-0000-0000-0000-000000000001', '11111111-1111-1111-1111-111111111101',
     ST_SetSRID(ST_MakePoint(-86.3012, 39.8678), 4326), NOW() - INTERVAL '1 day', NOW() - INTERVAL '1 day', 0, TRUE, '76000000-0000-0000-0000-000000000004')
ON CONFLICT (id) DO NOTHING;

INSERT INTO wildlife_observations (report_id, species_id, tentative_species_name, count, observed_at, notes, is_sensitive, is_invasive) VALUES
    ('75000000-0000-0000-0000-000000000001', '50000000-0000-0000-0000-000000000002', NULL, 2, NOW() - INTERVAL '5 hours', 'Spotted two great blue herons wading just off the north marsh boardwalk at sunrise.', FALSE, FALSE),
    ('75000000-0000-0000-0000-000000000004', '50000000-0000-0000-0000-000000000007', NULL, 15, NOW() - INTERVAL '1 day', 'Dense invasive garlic mustard patch sprouting along the east ridge switchback.', FALSE, TRUE)
ON CONFLICT (report_id) DO NOTHING;

INSERT INTO trail_condition_reports (report_id, condition_type_id, description, observed_at) VALUES
    ('75000000-0000-0000-0000-000000000002', '40000000-0000-0000-0000-000000000006', 'Thick morning ground fog rolling right over the bog while the ridge above stayed completely clear!', NOW() - INTERVAL '2 hours'),
    ('75000000-0000-0000-0000-000000000003', '40000000-0000-0000-0000-000000000002', 'Ankle-deep water near the second canyon narrows after yesterday''s storm.', NOW() - INTERVAL '18 hours')
ON CONFLICT (report_id) DO NOTHING;

INSERT INTO report_reviews (id, report_id, reviewer_id, previous_status_id, new_status_id, review_sequence, comments, reviewed_at) VALUES
    ('77000000-0000-0000-0000-000000000001', '75000000-0000-0000-0000-000000000001', '88888888-8888-8888-8888-888888888801', '30000000-0000-0000-0000-000000000001', '30000000-0000-0000-0000-000000000002', 1, 'Verified wetland sighting.', NOW() - INTERVAL '4 hours')
ON CONFLICT (id) DO NOTHING;

COMMIT;
