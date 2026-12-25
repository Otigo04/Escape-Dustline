// Deleting an account, at once and for good. Games before that ask without "now": they promise 14 days in which the player can take it
// back, and get them. The nightly run does those.

const DELETE_DAYS = 14;

function deleteAtOf(nk: nkruntime.Nakama, user: string): number {
    const found = readOne(nk, "account_delete", "main", user);
    return found ? found.value.due : 0;
}

function rpcAccountDelete(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = enter(ctx, nk, payload);
    if (call.error)
        return failure(call.error);
    if (call.data.confirm !== true)
        return failure("BAD_INPUT");
    if (call.data.now === true) {
        eraseNow(nk, call.user);
        return success({ deleted: true, deleteAt: 0 });
    }
    // asking twice does not start the time again
    const due = deleteAtOf(nk, call.user) || serverTime() + DELETE_DAYS * 86400;
    nk.storageWrite([secret("account_delete", "main", call.user, { due: due })]);
    return success({ deleteAt: due });
}

function rpcAccountKeep(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = enter(ctx, nk, payload);
    if (call.error)
        return failure(call.error);
    nk.storageDelete([{ collection: "account_delete", key: "main", userId: call.user }]);
    return success({ deleteAt: 0 });
}

// Everything that names the player goes. Nakama takes the storage, the sessions, the devices and the messages along with the account.
// The admin log keeps the account id: it has to show what admins did.
function eraseAccount(nk: nkruntime.Nakama, user: string): void {
    groupsOf(nk, user).forEach(function (m) {
        if (m.role === APPLICANT)
            leaveGroup(nk, m.group.id, user);
        else
            takeOut(nk, m, user);
    });
    nk.sqlExec("delete from user_edge where source_id = $1::uuid or destination_id = $1::uuid", [user]);
    nk.sqlExec("delete from storage where collection = 'report' and user_id = '" + SYSTEM + "' and value->>'offender' = $1", [user]);
    nk.sqlExec("update storage set value = jsonb_set(value, '{reports}', (select coalesce(jsonb_agg(r || case when r->>'user' = $1 then '{\"user\":\"\",\"note\":\"\"}'::jsonb else '{}'::jsonb end), '[]'::jsonb)"
        + " from jsonb_array_elements(value->'reports') r)) where collection = 'report' and user_id = '" + SYSTEM + "' and value->'reports' @> jsonb_build_array(jsonb_build_object('user', $1::text))", [user]);
    // letters to this player alone
    nk.sqlExec("delete from storage where collection = 'mail' and user_id = '" + SYSTEM + "' and value->'to' = jsonb_build_array($1::text)", [user]);
    nk.accountDeleteId(user, false);
    nk.localcacheDelete("presence/" + user);
}

// Noted first: should it break off halfway, the nightly run finishes it.
function eraseNow(nk: nkruntime.Nakama, user: string): void {
    nk.storageWrite([secret("account_delete", "main", user, { due: serverTime() })]);
    eraseAccount(nk, user);
}

// Nakama refuses the token of an erased account, but forgets that with a restart.
function isErased(nk: nkruntime.Nakama, user: string): boolean {
    return nk.usersGetId([user]).length === 0;
}

// Called every night by backup.sh with the server's key, after the backup.
function rpcSystemNightly(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    if (ctx.userId)
        throw { message: "CLOSED", code: nkruntime.Codes.PERMISSION_DENIED } as nkruntime.Error;
    let erased = 0, failed = 0;
    nk.sqlQuery("select user_id::text as id from storage where collection = 'account_delete' and (value->>'due')::bigint <= $1 limit 200", [serverTime()]).forEach(function (r) {
        try {
            eraseAccount(nk, r.id);
            erased++;
        } catch (e) {
            // the next night tries again
            failed++;
            logger.error("account %s could not be erased: %s", r.id, String(e));
        }
    });
    writeDay(nk);
    dropOldPictures(nk);
    return success({ erased: erased, failed: failed });
}

// The portal: 0 erases the account at once, 1 to 14 days leave that to the nightly run after them, -1 takes it back.
function rpcAdminAccountDelete(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = adminEnter(ctx, nk, payload, "delete", true);
    if (call.error)
        return failure(call.error);
    const days = call.data.days, user = otherOf(nk, call.data.userId);
    if (user === null || user.userId === SYSTEM)
        return failure("NOT_FOUND");
    if (days !== -1 && (!isCount(days) || days > DELETE_DAYS))
        return failure("BAD_INPUT");
    const before = deleteAtOf(nk, user.userId), due = days === -1 ? 0 : serverTime() + days * 86400;
    if (due === 0)
        nk.storageDelete([{ collection: "account_delete", key: "main", userId: user.userId }]);
    else
        nk.storageWrite([secret("account_delete", "main", user.userId, { due: due })]);
    // before it happens: nothing may be erased without a line in the log
    nk.storageWrite([logLine(nk, call, "account_delete", user.userId, { deleteAt: before }, { deleteAt: due, code: "#" + user.username })]);
    if (days === 0)
        eraseNow(nk, user.userId);
    return success({ deleteAt: due, deleted: days === 0 });
}
