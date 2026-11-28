/**
 * data.js — ADO.NET & SQL Server Connected Client Data Layer
 * 
 * Communicates with ASP.NET Core REST API backed by Microsoft SQL Server / LocalDB
 * using pure ADO.NET (SqlConnection, SqlCommand, SqlDataReader, SqlParameter).
 * Maintains an in-memory cache synchronized with the SQL database for instantaneous UI response.
 */

(function () {
    'use strict';

    // In-memory cache synced with SQL Server
    let _stations = [];
    let _slots = [];
    let _transformers = [];
    let _bookings = [];
    let _users = [];
    let _vehicles = [];

    const KEYS = {
        SESSION: 'evgrid-session',
        CURRENT_USER: 'evgrid-current-user'
    };

    // ── Synchronous HTTP Request Helper for Immediate Returns ────────────────
    function apiCall(endpoint, method = 'GET', body = null) {
        try {
            const xhr = new XMLHttpRequest();
            xhr.open(method, endpoint, false); // Synchronous XHR for seamless drop-in with existing views
            xhr.setRequestHeader('Content-Type', 'application/json');
            xhr.send(body ? JSON.stringify(body) : null);

            if (xhr.status >= 200 && xhr.status < 300) {
                return JSON.parse(xhr.responseText);
            }
            console.error('[EVGrid.data] HTTP ' + xhr.status + ' calling ' + endpoint, xhr.responseText);
        } catch (e) {
            console.error('[EVGrid.data] API error calling ' + endpoint, e);
        }
        return null;
    }

    // ── Sync with SQL Server Backend (Single Bootstrap Request) ───────────────
    function syncFromSqlDatabase() {
        try {
            const boot = apiCall('/api/bootstrap');
            if (boot) {
                if (Array.isArray(boot.stations)) _stations = boot.stations;
                if (Array.isArray(boot.slots)) _slots = boot.slots;
                if (Array.isArray(boot.transformers)) _transformers = boot.transformers;
                if (Array.isArray(boot.bookings)) _bookings = boot.bookings;
            }
        } catch (e) {
            console.warn('[EVGrid.data] Initial sync warning:', e);
        }
    }

    // Skip blocking DB sync on auth pages so Login/Register render instantaneously
    const _path = (window.location && window.location.pathname || '').toLowerCase();
    if (_path !== '/login' && _path !== '/register') {
        syncFromSqlDatabase();
    }

    // ── Stations CRUD (ADO.NET) ───────────────────────────────────────────────
    function getStations() {
        return _stations;
    }

    function getStationById(id) {
        return _stations.find(s => s.id === id) || null;
    }

    function addStation(station) {
        const created = apiCall('/api/stations', 'POST', station);
        if (created) {
            _stations.push(created);
            return created;
        }
        _stations.push(station);
        return station;
    }

    function updateStation(updated) {
        apiCall('/api/stations/' + encodeURIComponent(updated.id), 'PUT', updated);
        _stations = _stations.map(s => s.id === updated.id ? Object.assign({}, s, updated) : s);
    }

    function deleteStation(id) {
        apiCall('/api/stations/' + encodeURIComponent(id), 'DELETE');
        _stations = _stations.filter(s => s.id !== id);
        _slots = _slots.filter(s => s.stationId !== id);
    }

    // ── Charging Slots CRUD (ADO.NET) ─────────────────────────────────────────
    function getSlots() {
        return _slots;
    }

    function getSlotsByStation(stationId) {
        return _slots.filter(s => s.stationId === stationId);
    }

    function getSlotById(id) {
        return _slots.find(s => s.id === id) || null;
    }

    function addSlot(slot) {
        const created = apiCall('/api/slots', 'POST', slot);
        if (created) {
            _slots.push(created);
            return created;
        }
        _slots.push(slot);
        return slot;
    }

    function updateSlot(updated) {
        apiCall('/api/slots/' + encodeURIComponent(updated.id), 'PUT', updated);
        _slots = _slots.map(s => s.id === updated.id ? Object.assign({}, s, updated) : s);
    }

    function deleteSlot(id) {
        apiCall('/api/slots/' + encodeURIComponent(id), 'DELETE');
        _slots = _slots.filter(s => s.id !== id);
    }

    // ── Transformers (ADO.NET) ────────────────────────────────────────────────
    function getTransformers() {
        return _transformers;
    }

    function getTransformerById(id) {
        return _transformers.find(t => t.id === id) || null;
    }

    function updateTransformer(updated) {
        apiCall('/api/transformers/' + encodeURIComponent(updated.id) + '/load', 'PUT', { loadKw: updated.currentLoadKw });
        _transformers = _transformers.map(t => t.id === updated.id ? Object.assign({}, t, updated) : t);
    }

    // ── Bookings CRUD (ADO.NET SqlTransaction) ────────────────────────────────
    function getBookings() {
        return _bookings;
    }

    function getBookingById(id) {
        return _bookings.find(b => b.id === id) || null;
    }

    function getBookingsByUser(uid) {
        return _bookings.filter(b => b.userId === uid);
    }

    function addBooking(booking) {
        const payload = {
            id: booking.id || ('BK-' + Math.floor(10000 + Math.random() * 90000)),
            userId: booking.userId,
            stationId: booking.stationId,
            slotId: booking.slotId,
            stationName: booking.stationName,
            slotLabel: booking.slotLabel,
            chargerType: booking.chargerType,
            powerKw: booking.powerKw,
            scheduledStart: booking.scheduledStart || booking.startTime || new Date().toISOString(),
            scheduledEnd: booking.scheduledEnd || new Date(Date.now() + 3600000).toISOString(),
            durationMinutes: booking.durationMinutes || 60,
            estimatedEnergyKwh: booking.estimatedEnergyKwh || (booking.powerKw * 0.8),
            status: 'Confirmed',
            vehicleModel: booking.vehicleModel || 'EV',
            vehiclePlate: booking.vehiclePlate || 'DL 01 EV 8899',
            createdAt: new Date().toISOString()
        };

        const res = apiCall('/api/bookings', 'POST', payload);
        if (!res) {
            return null;
        }

        _bookings.unshift(res);

        // Re-sync stations and slots to reflect updated SQL loads
        syncFromSqlDatabase();

        return res;
    }

    function cancelBooking(id) {
        const res = apiCall('/api/bookings/' + encodeURIComponent(id) + '/cancel', 'POST');
        if (res && res.success) {
            _bookings = _bookings.map(b => b.id === id ? Object.assign({}, b, { status: 'Cancelled' }) : b);
            syncFromSqlDatabase();
            return true;
        }
        return false;
    }

    function completeBooking(id) {
        const res = apiCall('/api/bookings/' + encodeURIComponent(id) + '/complete', 'POST');
        if (res && res.success) {
            _bookings = _bookings.map(b => b.id === id ? Object.assign({}, b, { status: 'Completed' }) : b);
            syncFromSqlDatabase();
            return true;
        }
        return false;
    }

    function purgeHistoricBookings() {
        const res = apiCall('/api/bookings/purge', 'POST');
        if (res && res.success) {
            syncFromSqlDatabase();
            return true;
        }
        return false;
    }

    function resetDatabase() {
        const res = apiCall('/api/settings/reset-database', 'POST');
        if (res && res.success) {
            syncFromSqlDatabase();
            return true;
        }
        return false;
    }

    function saveSetting(key, value) {
        const res = apiCall('/api/settings', 'POST', { key: key, value: String(value) });
        return !!(res && res.success);
    }

    // ── Intelligent Allocation (Executed by C# AllocationService) ─────────────
    function evaluateIntelligentAllocation(request) {
        const res = apiCall('/api/allocation/evaluate', 'POST', {
            stationId: request.stationId,
            chargerType: request.chargerType,
            durationMinutes: request.durationMinutes,
            scheduledStart: request.scheduledStart || null,
            scheduledEnd: request.scheduledEnd || null,
            vehicleModel: request.vehicleModel,
            vehiclePlate: request.vehiclePlate
        });

        if (res) {
            return res;
        }

        return {
            success: false,
            error: 'Intelligent allocation engine could not reach server. Grid safety fallback active.'
        };
    }

    // ── Users & Authentication (SQL Server ADO.NET) ───────────────────────────
    function getUsers() {
        return _users;
    }

    function getUserById(id) {
        const res = apiCall('/api/auth/user/' + encodeURIComponent(id));
        return res || null;
    }

    function getUserByEmail(email) {
        // Query server
        return null;
    }

    function registerUser(userData) {
        const payload = {
            fullName: userData.fullName,
            email: userData.email,
            password: userData.password,
            phone: userData.phone,
            vehicleModel: userData.evModel || userData.vehicleModel,
            vehiclePlate: userData.vehicleNumber || userData.vehiclePlate,
            batteryCapacity: parseFloat(userData.batteryCapacity) || 40.0,
            role: 'User'
        };

        const res = apiCall('/api/auth/register', 'POST', payload);
        if (res && res.success) {
            return { success: true, user: res.user };
        }
        return { success: false, error: res ? res.error : 'Registration failed.' };
    }

    function updateUser(updated) {
        apiCall('/api/auth/user', 'PUT', updated);

        const session = getSession();
        if (session && session.id === updated.id) {
            saveSession(Object.assign({}, session, updated));
        }
    }

    function login(email, password) {
        const res = apiCall('/api/auth/login', 'POST', { email: email, password: password });
        if (res && res.success) {
            saveSession(res.user);
            return { success: true, user: res.user };
        }
        return { success: false, error: res ? res.error : 'Invalid credentials.' };
    }

    function getSession() {
        try {
            const raw = sessionStorage.getItem(KEYS.SESSION);
            return raw ? JSON.parse(raw) : null;
        } catch (e) {
            return null;
        }
    }

    function saveSession(user) {
        const sessionObj = {
            id: user.id,
            email: user.email,
            role: user.role,
            fullName: user.fullName,
            vehicleModel: user.vehicleModel || user.evModel || '',
            vehiclePlate: user.vehiclePlate || user.vehicleNumber || '',
            batteryCapacity: user.batteryCapacity || 40.0
        };
        sessionStorage.setItem(KEYS.SESSION, JSON.stringify(sessionObj));
        sessionStorage.setItem(KEYS.CURRENT_USER, JSON.stringify(user));
    }

    function clearSession() {
        sessionStorage.removeItem(KEYS.SESSION);
        sessionStorage.removeItem(KEYS.CURRENT_USER);
    }

    function logout() {
        clearSession();
        apiCall('/api/auth/logout', 'POST');
    }

    function isLoggedIn() {
        return !!getSession();
    }

    function isAdmin() {
        const s = getSession();
        return s && s.role === 'Admin';
    }

    // ── Computed Helpers ──────────────────────────────────────────────────────
    function getAvailableSlotCount(stationId) {
        return _slots.filter(s => s.stationId === stationId && s.status === 'Available').length;
    }

    function getTransformerLoadPercent(transformerId) {
        const t = getTransformerById(transformerId);
        if (!t || t.capacityKw === 0) return 0;
        return Math.round((t.currentLoadKw / t.capacityKw) * 100 * 10) / 10;
    }

    function getVehicles() { return _vehicles; }
    function getVehiclesByUser(uid) { return _vehicles.filter(v => v.userId === uid); }
    function addVehicle(v) { _vehicles.push(v); return v; }

    function generateId(prefix) {
        return prefix + '-' + Date.now().toString(36) + '-' + Math.random().toString(36).slice(2, 6);
    }

    function generateBookingId() {
        return 'BK-' + Math.floor(10000 + Math.random() * 90000);
    }

    // Session is stored in sessionStorage — starts logged out when browser is reopened,
    // and persists across page navigation while the tab/browser is open.

    // ── Public API ────────────────────────────────────────────────────────────
    window.EVGrid = window.EVGrid || {};
    window.EVGrid.data = {
        // Stations (ADO.NET)
        getStations, getStationById, addStation, updateStation, deleteStation,
        // Slots (ADO.NET)
        getSlots, getSlotById, getSlotsByStation, addSlot, updateSlot, deleteSlot,
        // Transformers (ADO.NET)
        getTransformers, getTransformerById, updateTransformer,
        // Bookings (ADO.NET Transactions)
        getBookings, getBookingById, getBookingsByUser, addBooking, cancelBooking, completeBooking, purgeHistoricBookings,
        // Settings & Admin (ADO.NET)
        saveSetting, resetDatabase,
        // Intelligent Allocation (C# AllocationService on Server)
        evaluateIntelligentAllocation,
        // Users & Auth (ADO.NET)
        getUsers, getUserById, getUserByEmail, registerUser, updateUser,
        // Session
        getSession, isLoggedIn, isAdmin, login, logout,
        // Computed helpers
        getAvailableSlotCount, getTransformerLoadPercent,
        // Vehicles & Utils
        getVehicles, getVehiclesByUser, addVehicle, generateId, generateBookingId,
        // Manual Sync trigger
        syncFromSqlDatabase
    };
}());
