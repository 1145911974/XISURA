use crate::HardwareError;
use serde::{de::DeserializeOwned, Serialize};
use std::fs::{self, File};
use std::io::Write;
use std::marker::PhantomData;
use std::path::{Path, PathBuf};

/// Crash-safe atomic file replacement (overwrite-safe on Windows via `MoveFileExW`).
pub fn atomic_write_bytes(path: &Path, bytes: &[u8]) -> Result<(), std::io::Error> {
    if let Some(parent) = path.parent() {
        fs::create_dir_all(parent)?;
    }
    let tmp = path.with_extension(format!(
        "{}.tmp",
        path.extension().and_then(|e| e.to_str()).unwrap_or("dat")
    ));
    {
        let mut file = File::create(&tmp)?;
        file.write_all(bytes)?;
        file.sync_all()?;
    }
    replace_file(&tmp, path)?;
    Ok(())
}

#[cfg(windows)]
fn replace_file(src: &Path, dst: &Path) -> Result<(), std::io::Error> {
    use std::os::windows::ffi::OsStrExt;
    use windows_sys::Win32::Storage::FileSystem::{
        MoveFileExW, MOVEFILE_REPLACE_EXISTING, MOVEFILE_WRITE_THROUGH,
    };

    let src_w: Vec<u16> = src.as_os_str().encode_wide().chain(std::iter::once(0)).collect();
    let dst_w: Vec<u16> = dst.as_os_str().encode_wide().chain(std::iter::once(0)).collect();
    // SAFETY: both buffers are valid NUL-terminated UTF-16 paths.
    let ok = unsafe {
        MoveFileExW(
            src_w.as_ptr(),
            dst_w.as_ptr(),
            MOVEFILE_REPLACE_EXISTING | MOVEFILE_WRITE_THROUGH,
        )
    };
    if ok == 0 {
        return Err(std::io::Error::last_os_error());
    }
    Ok(())
}

#[cfg(not(windows))]
fn replace_file(src: &Path, dst: &Path) -> Result<(), std::io::Error> {
    fs::rename(src, dst)
}

/// Generic crash-safe JSON persistence store for presets, automation config, and LKG state.
pub struct AtomicJsonStore<T> {
    path: PathBuf,
    _marker: PhantomData<T>,
}

impl<T> AtomicJsonStore<T> {
    pub fn new(path: impl Into<PathBuf>) -> Self {
        Self {
            path: path.into(),
            _marker: PhantomData,
        }
    }

    pub fn path(&self) -> &Path {
        &self.path
    }
}

impl<T: Serialize + DeserializeOwned> AtomicJsonStore<T> {
    pub fn write(&self, value: &T) -> Result<(), HardwareError> {
        let bytes = serde_json::to_vec_pretty(value)?;
        atomic_write_bytes(&self.path, &bytes)?;
        Ok(())
    }

    pub fn read(&self) -> Result<Option<T>, HardwareError> {
        if !self.path.exists() {
            return Ok(None);
        }
        let bytes = fs::read(&self.path)?;
        Ok(Some(serde_json::from_slice(&bytes)?))
    }

    pub fn clear(&self) -> Result<(), HardwareError> {
        if self.path.exists() {
            fs::remove_file(&self.path)?;
        }
        Ok(())
    }
}

#[derive(Debug, Clone, PartialEq, Eq, Serialize, serde::Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct JournalEntry {
    pub operation_id: String,
    pub before_wire_mode: u8,
    pub target_wire_mode: u8,
    pub committed: bool,
}

/// Write-ahead journal dedicated to hardware mode transitions and crash recovery.
pub struct WalJournal {
    store: AtomicJsonStore<JournalEntry>,
}

impl WalJournal {
    pub fn new(path: impl Into<PathBuf>) -> Self {
        Self {
            store: AtomicJsonStore::new(path),
        }
    }

    pub fn path(&self) -> &Path {
        self.store.path()
    }

    pub fn write(&self, entry: &JournalEntry) -> Result<(), HardwareError> {
        self.store.write(entry)
    }

    pub fn read(&self) -> Result<Option<JournalEntry>, HardwareError> {
        self.store.read()
    }

    pub fn clear(&self) -> Result<(), HardwareError> {
        self.store.clear()
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn wal_overwrites_atomically_on_windows_and_clears() {
        let dir = tempfile::tempdir().unwrap();
        let journal = WalJournal::new(dir.path().join("wal.json"));
        assert!(journal.read().unwrap().is_none());

        let pending = JournalEntry {
            operation_id: "op-1".to_owned(),
            before_wire_mode: 0,
            target_wire_mode: 1,
            committed: false,
        };
        journal.write(&pending).unwrap();
        assert_eq!(journal.read().unwrap(), Some(pending.clone()));

        let committed = JournalEntry { committed: true, ..pending };
        journal.write(&committed).unwrap();
        assert_eq!(journal.read().unwrap(), Some(committed));

        journal.clear().unwrap();
        assert!(journal.read().unwrap().is_none());
    }
}
